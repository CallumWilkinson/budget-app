import { act, fireEvent, screen, within } from '@testing-library/react';
import { appears, open, openBrowserEdition, serve } from './test-setup';

const emptySpending = { months: [], envelopes: [] };

/** Stands in for the browser's own list of what a page asked for. */
function watchRequests(): (...addresses: string[]) => void {
  let report: (list: { getEntries: () => { name: string }[] }) => void;

  vi.stubGlobal(
    'PerformanceObserver',
    class {
      constructor(callback: typeof report) {
        report = callback;
      }

      observe = vi.fn();
      disconnect = vi.fn();
    },
  );

  return (...addresses) => {
    act(() => {
      report({
        getEntries: () =>
          addresses.map((address) => ({
            name: new URL(address, document.baseURI).href,
          })),
      });
    });
  };
}

describe('the front page', () => {
  it('Given example money, When the app opens, Then it says that money matters stay here', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: true } });

    // When
    openBrowserEdition();

    // Then
    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(
      'A truly private budgeting app',
    );
  });

  it('Given the first page, When a visitor wants to know why it was built, Then that page opens', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: true } });
    openBrowserEdition();

    // When
    fireEvent.click(
      await screen.findByRole('link', { name: 'Why I built this' }),
    );

    // Then
    expect(
      await screen.findByText(/giving a company I don’t know a view/),
    ).toBeVisible();
  });

  it('Given the story, When a visitor wants proof, Then its link leads to how to check it', async () => {
    // Given
    serve({});

    // When
    openBrowserEdition('why');

    // Then
    expect(
      await screen.findByRole('link', { name: 'Check it yourself' }),
    ).toHaveAttribute('href', '#/private');
  });

  it('Given example money, When the app opens, Then four buttons lead to the app and the pages about it', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: true } });

    // When
    openBrowserEdition();
    await screen.findByRole('link', { name: 'Go to the app' });

    // Then
    expect(
      within(screen.getByRole('main'))
        .getAllByRole('link')
        .map((link) => [link.textContent, link.getAttribute('href')]),
    ).toEqual([
      ['Go to the app', '#/spending'],
      ['Why I built this', '#/why'],
      ['How it works', '#/how'],
      ['AI workflow used to build this app', '#/built'],
    ]);
  });

  it('Given example money, When the app opens, Then the app’s tabs wait until it is used', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: true } });

    // When
    openBrowserEdition();
    await screen.findByRole('link', { name: 'Go to the app' });

    // Then
    expect(screen.queryByRole('navigation')).toBeNull();
  });

  it('Given a budget that can’t be read, When the app opens, Then its tabs are a way out', async () => {
    // Given
    serve({ 'GET budget/2026-12': new Response(null, { status: 500 }) });

    // When
    openBrowserEdition();

    // Then
    expect(await screen.findByRole('navigation')).toBeVisible();
  });

  for (const page of ['how', 'built']) {
    it(`Given a server that keeps the budget, When the page ${page} opens, Then the app’s tabs and menu aren’t there`, async () => {
      // Given
      serve({});

      // When
      open(page);
      await screen.findByText('‹ Back');

      // Then
      expect([
        screen.queryByRole('navigation'),
        screen.queryByRole('button', { name: 'Menu' }),
      ]).toEqual([null, null]);
    });
  }

  for (const page of ['private', 'why', 'how', 'built']) {
    it(`Given the page ${page} about the app, When it opens, Then it has a way back instead of the app’s tabs and menu`, async () => {
      // Given
      serve({ 'GET budget/2026-12': { isExample: true } });

      // When
      openBrowserEdition(page);
      await screen.findByText('‹ Back');

      // Then
      expect([
        screen.queryByRole('navigation'),
        screen.queryByRole('button', { name: 'Menu' }),
      ]).toEqual([null, null]);
    });
  }

  it('Given a server that keeps the budget, When the address of the first page is opened, Then the app’s tabs are there', async () => {
    // Given
    serve({ 'GET accounts': [], 'GET budget/2026-12': { envelopes: [] } });

    // When
    open('home');

    // Then
    expect(await screen.findByRole('navigation')).toBeVisible();
  });

  it('Given a server that keeps the budget, When the address of the first page is opened, Then the Budget tab is lit', async () => {
    // Given
    serve({ 'GET accounts': [], 'GET budget/2026-12': { envelopes: [] } });

    // When
    open('home');

    // Then
    expect(
      await screen.findByRole('link', { current: true }),
    ).toHaveAccessibleName('Budget');
  });

  it('Given somebody’s own money, When the app opens, Then it goes to where the money went', async () => {
    // Given
    serve({
      'GET budget/2026-12': { isExample: false },
      'GET spending/2026-12': emptySpending,
    });

    // When
    openBrowserEdition();
    await screen.findByText('Went out');

    // Then
    expect(window.location.hash).toBe('#/spending');
  });

  it('Given somebody’s own money, When the counter is followed, Then the page about privacy still opens', async () => {
    // Given
    serve({ 'GET budget/2026-12': { isExample: false } });

    // When
    openBrowserEdition('private');

    // Then
    expect(await screen.findByRole('img')).toHaveAccessibleName(
      /they stay on your computer, and the internet gets nothing/,
    );
  });

  for (const { page, name } of [
    { page: 'private', name: 'the page about privacy' },
    { page: 'why', name: 'why it was built' },
  ]) {
    it(`Given a server that keeps the budget, When somebody asks for ${name}, Then it opens the budget`, async () => {
      // Given
      serve({ 'GET accounts': [], 'GET budget/2026-12': { envelopes: [] } });

      // When
      open(page);
      await screen.findByRole('navigation');

      // Then
      expect(await appears(/^(How your data stays|Why I built)/)).toBe(false);
    });
  }
});

describe('the small print', () => {
  for (const { place, address, link } of [
    {
      place: 'a browser',
      address: 'https://callumwilkinson.github.io/budget-app/',
      link: 'logs the internet address of everyone who opens it',
    },
    {
      place: 'the Windows app',
      address: 'https://budget-ledger.example/',
      link: 'sends Microsoft some technical data',
    },
  ]) {
    it(`Given ${place}, When somebody checks what is private, Then it says who learns what`, async () => {
      // Given
      vi.stubGlobal('location', new URL(address));
      serve({ 'GET budget/2026-12': { isExample: false } });

      // When
      openBrowserEdition('private');

      // Then
      expect(await screen.findByText(link)).toHaveAttribute('href');
    });
  }
});

describe('the counter of what is sent', () => {
  const ownFiles = [
    'assets/index-Ckrk7Ykh.css',
    '_framework/dotnet.native.brtyf2p7t5.wasm',
    'favicon.svg',
    'icon-192.png',
    'manifest.webmanifest',
  ];

  it('Given the app fetches its own files, When they arrive, Then nothing counts as sent', async () => {
    // Given
    const request = watchRequests();
    serve({ 'GET accounts': [] });
    openBrowserEdition('accounts');

    // When
    request(...ownFiles);

    // Then
    expect(await screen.findByText('Sent to the internet: 0')).toHaveAttribute(
      'class',
      'sent',
    );
  });

  const others = [
    'usage',
    'usage/12.50',
    'usage/favicon.svg',
    'favicon.svg?spent=12.50',
    'icon-1250.png',
    'icon-192.svg',
    'bakery/assets/index-Ckrk7Ykh.css',
    'assets/index-Ckrk7Ykh.css?spent=12.50',
    'https://example.com/_framework/dotnet.js',
  ];

  for (const address of others) {
    it(`Given a page that asks for ${address}, When it does so twice, Then both are counted`, async () => {
      // Given
      const request = watchRequests();
      serve({ 'GET accounts': [] });
      openBrowserEdition('accounts');

      // When
      request(address, ...ownFiles);
      request(address);

      // Then
      expect(
        await screen.findByText('Sent to the internet: 2'),
      ).toBeInTheDocument();
    });
  }

  it('Given something was sent, When the counter shows it, Then it stands out', async () => {
    // Given
    const request = watchRequests();
    serve({ 'GET accounts': [] });
    openBrowserEdition('accounts');

    // When
    request('usage');

    // Then
    expect(await screen.findByText(/^Sent to the internet/)).toHaveClass(
      'short',
    );
  });

  it('Given a server that keeps the budget, When a page opens, Then there is no counter', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('accounts');
    await screen.findByRole('navigation');

    // Then
    expect(await appears(/^Sent to the internet/)).toBe(false);
  });
});
