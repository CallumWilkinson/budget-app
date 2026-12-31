import { IDBFactory, IDBObjectStore } from 'fake-indexeddb';

vi.unmock('./localServer');

const page = 'http://localhost:3000/_framework/dotnet.js';

/** Stands in for the C# that answers in the browser. What it is sent is what it saves, except when it is only asked. */
class PretendEngine {
  lines: string[] = [];
  opened = 0;

  Open = (saved: string[]): string | null => {
    if (saved.includes('damaged')) {
      return 'That line can’t be read.';
    }

    this.opened += 1;
    this.lines = [...saved];

    return null;
  };

  Answer = (method: string, address: string, json: string): Promise<string> => {
    const saved =
      method === 'GET' ? [] : [address === 'examples' ? 'example' : json];
    this.lines.push(...saved);

    return Promise.resolve(
      JSON.stringify({
        status: method === 'GET' ? 200 : 201,
        type: 'text/plain',
        body: `${method} ${address}: ${this.lines.join(', ')}`,
        saved,
      }),
    );
  };
}

/** Opens the app in a tab, which shares what is saved with every other tab. */
async function openTab(starts = 0) {
  const engine = new PretendEngine();
  let failures = starts;
  vi.resetModules();
  vi.doMock(page, () => ({
    dotnet: {
      create: () => {
        failures -= 1;

        return failures >= 0
          ? Promise.reject(new Error('The internet dropped.'))
          : Promise.resolve({
              getConfig: () => ({ mainAssemblyName: 'BudgetLedger.Browser' }),
              getAssemblyExports: (assembly: string) =>
                Promise.resolve(
                  assembly === 'BudgetLedger.Browser'
                    ? { BudgetLedger: { Browser: { Engine: engine } } }
                    : {},
                ),
            });
      },
    },
  }));
  const app = await import('./localServer');

  return {
    engine,
    ...app,
    save: (body: string) => app.answer('entries', { method: 'POST', body }),
    look: async () => (await app.answer('entries')).text(),
  };
}

/** Stands in for the C# that keeps the budget in one file, in the Windows app. */
class PretendFile {
  text = '';

  Read = () => Promise.resolve(this.text);

  LastLine = () => Promise.resolve(this.text.split('\n').at(-2) ?? '');

  Add = (lines: string) => {
    this.text += lines;

    return Promise.resolve();
  };

  Replace = (lines: string) => {
    this.text = lines;

    return Promise.resolve();
  };
}

/** Makes the browser edition run as if it is inside the Windows app. */
function useWindowsApp(): PretendFile {
  const budgetFile = new PretendFile();
  vi.stubGlobal('location', new URL('https://budget-ledger.example/'));
  vi.stubGlobal('chrome', { webview: { hostObjects: { budgetFile } } });

  return budgetFile;
}

const persist = vi.fn(() => Promise.resolve(true));

beforeEach(() => {
  let last: Promise<unknown> = Promise.resolve();
  persist.mockClear();
  vi.stubGlobal('indexedDB', new IDBFactory());
  vi.stubGlobal('navigator', {
    storage: { persist },
    locks: {
      request: (_name: string, work: () => Promise<unknown>) =>
        (last = last.then(work, work)),
    },
  });
});

describe('the server in the browser', () => {
  it('Given a first visit, When the app asks, Then it starts with example money', async () => {
    // Given
    const { look } = await openTab();

    // When
    const answer = await look();

    // Then
    expect(answer).toBe('GET entries: example');
  });

  it('Given a change, When it is saved, Then the answer is passed on whole', async () => {
    // Given
    const { save } = await openTab();

    // When
    const answer = await save('lamp');

    // Then
    expect([
      answer.status,
      answer.headers.get('Content-Type'),
      await answer.text(),
    ]).toEqual([201, 'text/plain', 'POST entries: example, lamp']);
  });

  it('Given something saved, When the app opens again, Then it is still there, in order', async () => {
    // Given
    const { save } = await openTab();
    await save('lamp');
    await save('chair');

    // When
    const { look } = await openTab();

    // Then
    expect(await look()).toBe('GET entries: example, lamp, chair');
  });

  it('Given two tabs, When one saves, Then the other knows', async () => {
    // Given
    const first = await openTab();
    await first.look();
    const second = await openTab();
    await second.look();

    // When
    await first.save('lamp');

    // Then
    expect(await second.look()).toBe('GET entries: example, lamp');
  });

  it('Given nothing new was saved elsewhere, When the app asks again, Then it doesn’t read everything again', async () => {
    // Given
    const { engine, look, save } = await openTab();
    await look();
    const before = engine.opened;

    // When
    await save('lamp');
    await look();

    // Then
    expect(engine.opened).toBe(before);
  });

  it('Given the app couldn’t load, When it is asked again, Then it tries again', async () => {
    // Given
    const { look } = await openTab(1);
    await look().catch(() => null);

    // When
    const answer = await look();

    // Then
    expect(answer).toBe('GET entries: example');
  });

  it('Given saving failed, When the app asks again, Then what wasn’t saved is gone', async () => {
    // Given
    const { look, save } = await openTab();
    await look();
    const add = vi
      .spyOn(IDBObjectStore.prototype, 'add')
      .mockImplementationOnce(function (this: IDBObjectStore) {
        this.transaction.abort();

        return {} as IDBRequest<IDBValidKey>;
      });

    // When
    await save('lamp').catch(() => null);
    add.mockRestore();

    // Then
    expect(await look()).toBe('GET entries: example');
  });

  it('Given somebody only looks, When the example is there already, Then the browser isn’t asked to keep anything', async () => {
    // Given
    const { look } = await openTab();
    await look();

    // When
    await look();

    // Then
    expect(persist).not.toHaveBeenCalled();
  });

  it('Given a change, When it is saved, Then the browser is asked to keep it', async () => {
    // Given
    const { save } = await openTab();

    // When
    await save('lamp');

    // Then
    expect(persist).toHaveBeenCalledOnce();
  });
});

describe('backups', () => {
  it('Given something saved, When it is backed up, Then the first line says how many follow', async () => {
    // Given
    const { backUp, save } = await openTab();
    await save('lamp');

    // When
    const copy = await backUp();

    // Then
    expect(copy).toBe('Budget Ledger backup, 2 lines\nexample\nlamp');
  });

  it('Given a budget, When a copy is restored, Then only the copy is there', async () => {
    // Given
    const { look, restore, save } = await openTab();
    await save('lamp');

    // When
    await restore('Budget Ledger backup, 2 lines\r\nbed\r\ntable\r\n');

    // Then
    expect(await look()).toBe('GET entries: bed, table');
  });

  it('Given a restored copy, When the app opens again, Then the copy is what was saved', async () => {
    // Given
    const { restore } = await openTab();
    await restore('Budget Ledger backup, 1 lines\nbed');

    // When
    const { look } = await openTab();

    // Then
    expect(await look()).toBe('GET entries: bed');
  });

  it('Given a copy, When it is restored, Then the browser is asked to keep it', async () => {
    // Given
    const { restore } = await openTab();

    // When
    await restore('Budget Ledger backup, 1 lines\nbed');

    // Then
    expect(persist).toHaveBeenCalledOnce();
  });

  for (const { file, text, reason } of [
    {
      file: 'cut off',
      text: 'Budget Ledger backup, 2 lines\nbed',
      reason: 'That isn’t a copy of a budget, or part of it is missing.',
    },
    {
      file: 'damaged',
      text: 'Budget Ledger backup, 1 lines\ndamaged',
      reason: 'That line can’t be read.',
    },
  ]) {
    it(`Given a copy that is ${file}, When it is restored, Then it says why not`, async () => {
      // Given
      const { restore, Unreadable } = await openTab();

      // When
      const refused = restore(text);

      // Then
      await expect(refused).rejects.toThrow(new Unreadable(reason));
    });

    it(`Given a copy that is ${file}, When it is restored, Then the budget stays as it was`, async () => {
      // Given
      const { look, restore, save } = await openTab();
      await save('lamp');

      // When
      await restore(text).catch(() => null);

      // Then
      expect(await look()).toBe('GET entries: example, lamp');
    });
  }

  it('Given a budget, When everything is deleted, Then the example money is back', async () => {
    // Given
    const { deleteAll, look, save } = await openTab();
    await save('lamp');

    // When
    await deleteAll();

    // Then
    expect(await look()).toBe('GET entries: example');
  });
});

describe('the server in the Windows app', () => {
  it('Given no budget yet, When something is saved, Then the file has it after the example money, one line each', async () => {
    // Given
    const file = useWindowsApp();
    const { save } = await openTab();

    // When
    await save('lamp');

    // Then
    expect(file.text).toBe('example\nlamp\n');
  });

  it('Given something saved, When the app opens again, Then it is still there, in order', async () => {
    // Given
    useWindowsApp();
    const { save } = await openTab();
    await save('lamp');
    await save('chair');

    // When
    const { look } = await openTab();

    // Then
    expect(await look()).toBe('GET entries: example, lamp, chair');
  });

  it('Given a budget, When a copy is restored, Then the file has only what the copy has', async () => {
    // Given
    const file = useWindowsApp();
    const { restore, save } = await openTab();
    await save('lamp');

    // When
    await restore('Budget Ledger backup, 2 lines\nbed\nchair');

    // Then
    expect(file.text).toBe('bed\nchair\n');
  });
});
