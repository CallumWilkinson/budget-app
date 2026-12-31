import { fireEvent, screen } from '@testing-library/react';
import {
  appears,
  open,
  openBrowserEdition,
  press,
  refusal,
  serve,
} from './test-setup';

const accounts = {
  'GET accounts': [
    { id: 'a1', name: 'Everyday', openedOn: '2026-01-01', balance: 5000 },
  ],
};

const noMoney = {
  'GET accounts': [],
  'GET budget/2026-12': { isExample: false },
};

/** What the browser is told to download, as the name, the kind and the text of each file. */
function downloads(): () => Promise<string[]> {
  const files: Promise<string>[] = [];
  let latest = new Blob();
  vi.spyOn(URL, 'createObjectURL').mockImplementation((file) => {
    latest = file as Blob;

    return 'blob:file';
  });
  vi.spyOn(URL, 'revokeObjectURL').mockReturnValue();
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
    this: HTMLAnchorElement,
  ) {
    const { download, href } = this;
    const { type } = latest;
    files.push(
      latest.text().then((text) => [download, href, type, text].join(' | ')),
    );
  });

  return async () => {
    await vi.waitUntil(() => files.length > 0, { timeout: 500, interval: 5 });

    return Promise.all(files);
  };
}

async function choose(text: string): Promise<void> {
  fireEvent.change(await screen.findByLabelText('Your copy'), {
    target: { files: [new File([text], 'budget.txt')] },
  });
}

afterEach(() => {
  vi.restoreAllMocks();
  vi.resetAllMocks();
});

describe('the edition without a server', () => {
  it('Given nobody signed in, When it opens, Then it shows the money anyway', async () => {
    // Given
    serve({ ...accounts, 'GET auth/me': refusal(401) });

    // When
    openBrowserEdition('accounts');

    // Then
    expect(await screen.findByText('Everyday')).toBeInTheDocument();
  });

  it('Given no page in the address, When it opens, Then it shows where the money went', async () => {
    // Given
    serve({
      'GET budget/2026-12': { isExample: false },
      'GET spending/2026-12': { months: [], envelopes: [] },
    });

    // When
    openBrowserEdition();

    // Then
    expect(await screen.findByText('Went out')).toBeInTheDocument();
  });

  it('Given somebody with a bank file, When they add it, Then the page says that it stays on this computer', async () => {
    // Given
    serve(noMoney);

    // When
    openBrowserEdition('bank-file');

    // Then
    expect(
      await screen.findByText(/The file stays on this computer/),
    ).toBeInTheDocument();
  });

  it('Given one person on one computer, When More opens, Then nothing is about signing in or sharing', async () => {
    // Given
    serve(accounts);

    // When
    openBrowserEdition('more');
    await screen.findByText('Back up or restore');

    // Then
    expect(
      screen.queryByText(/^(Sign out|Share this budget|Change password)$/),
    ).toBeNull();
  });

  it('Given a server that keeps the budget, When More opens, Then backups aren’t mentioned', async () => {
    // Given
    serve(accounts);

    // When
    open('more');
    await screen.findByText('Sign out');

    // Then
    expect(await appears('Back up or restore')).toBe(false);
  });

  it('Given a server that keeps the budget, When More opens, Then the spreadsheet is a file to save', async () => {
    // Given
    serve(accounts);

    // When
    open('more');

    // Then
    expect(
      await screen.findByRole('link', { name: /^Download a spreadsheet/ }),
    ).toHaveAttribute('download');
  });

  it('Given entries, When they are downloaded as a spreadsheet, Then the file is made here', async () => {
    // Given
    const files = downloads();
    serve({
      ...accounts,
      'GET entries/export': new Response('Date,Kind', {
        headers: { 'Content-Type': 'text/csv' },
      }),
    });
    openBrowserEdition('more');

    // When
    fireEvent.click(await screen.findByText('Download a spreadsheet'));

    // Then
    expect(await files()).toEqual([
      'budget.csv | blob:file | text/csv | Date,Kind',
    ]);
  });

  it('Given a file that can’t be made, When it is asked for, Then the reason shows', async () => {
    // Given
    serve({ ...accounts, 'GET entries/export': refusal(400, 'Not today.') });
    openBrowserEdition('more');

    // When
    fireEvent.click(await screen.findByText('Download a spreadsheet'));

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent('Not today.');
  });

  it('Given a browser that won’t open the budget, When a page opens, Then it says to reload', async () => {
    // Given
    serve({ 'GET accounts': new Error('Disk full') });

    // When
    openBrowserEdition('accounts');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Your budget couldn’t be opened or saved. Reload the page and try again.',
    );
  });
});

describe('backups', () => {
  it('Given a budget, When a copy is downloaded, Then the file has all of it and today’s date', async () => {
    // Given
    const files = downloads();
    const { backUp } = openBrowserEdition('backup');
    backUp.mockResolvedValue('first line\nsecond line');

    // When
    await press('Download a copy');

    // Then
    expect(await files()).toEqual([
      'budget-2026-12-24.txt | blob:file | text/plain | first line\nsecond line',
    ]);
  });

  it('Given a copy, When it is used, Then it replaces the budget', async () => {
    // Given
    const { restore } = openBrowserEdition('backup');
    await choose('first line');

    // When
    await press('Replace with this copy');
    await screen.findByText('Done. This is the budget from your copy.');

    // Then
    expect(restore.mock.calls).toEqual([['first line']]);
  });

  it('Given a file that isn’t a copy, When it is used, Then the reason shows', async () => {
    // Given
    const { restore } = openBrowserEdition('backup');
    const { Unreadable } = await import('./localServer');
    restore.mockRejectedValue(new Unreadable('That isn’t a budget.'));
    await choose('My shopping list');

    // When
    await press('Replace with this copy');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'That isn’t a budget.',
    );
  });

  it('Given no file, When a copy is used, Then it asks for the file', async () => {
    // Given
    openBrowserEdition('backup');

    // When
    await press('Replace with this copy');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Choose your copy first.',
    );
  });

  it('Given a copy that was used, When the button is pressed again, Then it isn’t used twice', async () => {
    // Given
    const { restore } = openBrowserEdition('backup');
    await choose('first line');
    await press('Replace with this copy');
    await screen.findByText('Done. This is the budget from your copy.');

    // When
    await press('Replace with this copy');
    await screen.findByText('Choose your copy first.');

    // Then
    expect(restore.mock.calls).toEqual([['first line']]);
  });

  it('Given a budget, When everything is deleted, Then that is done', async () => {
    // Given
    const { deleteAll } = openBrowserEdition('backup');

    // When
    await press('Delete everything');
    await screen.findByText('Deleted.');

    // Then
    expect(deleteAll).toHaveBeenCalledOnce();
  });

  for (const { place, address, warning } of [
    {
      place: 'a browser',
      address: 'https://callumwilkinson.github.io/budget-app/',
      warning: /Clearing the browser’s data deletes it/,
    },
    {
      place: 'the Windows app',
      address: 'https://budget-ledger.example/',
      warning: /removing the app deletes it/,
    },
  ]) {
    it(`Given ${place}, When the backup page opens, Then it says what would delete the budget`, async () => {
      // Given
      vi.stubGlobal('location', new URL(address));

      // When
      openBrowserEdition('backup');

      // Then
      expect(await screen.findByText(warning)).toBeVisible();
    });
  }

  it('Given the Windows app, When the backup page opens, Then it offers to delete the budget from the computer', async () => {
    // Given
    vi.stubGlobal('location', new URL('https://budget-ledger.example/'));

    // When
    openBrowserEdition('backup');

    // Then
    expect(
      await screen.findByText('Delete this budget from this computer'),
    ).toBeVisible();
  });
});
