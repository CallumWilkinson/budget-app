/** Opens the app at an address, then goes to the others one by one. Returns where the back button leads. */
async function backAfter(...addresses: string[]): Promise<string> {
  const [first = '', ...others] = addresses;
  window.location.hash = `#/${first}`;
  await arrived();
  // The app keeps the way somebody came for as long as it is open.
  vi.resetModules();
  const { cameFrom } = await import('./route');

  for (const address of others) {
    window.location.hash = `#/${address}`;
    await arrived();
  }

  return cameFrom();
}

function arrived(): Promise<unknown> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('the way back', () => {
  const ways = [
    { by: ['budget/2026-11', 'envelope/e1'], to: 'budget/2026-11' },
    { by: ['spending', 'envelope/e1/2026-12'], to: 'spending' },
    {
      by: ['spending', 'envelope/e1/2026-12', 'envelope/e1/2026-11'],
      to: 'spending',
    },
    { by: ['more', 'year', 'envelope/e1'], to: 'year' },
    { by: ['more', 'history', 'changes', 'history'], to: 'more' },
    {
      by: ['more', 'accounts', 'account/a1', 'fix/2026-12/s1'],
      to: 'account/a1',
    },
    { by: ['more', 'check-file', 'import/a1'], to: 'check-file' },
    { by: ['more', 'bills', 'spending', 'shops'], to: 'spending' },
    { by: ['bank-file'], to: 'spending' },
    { by: ['envelope/e1'], to: 'budget' },
    { by: ['fix/2026-12/s1'], to: 'activity' },
    { by: ['account/a1'], to: 'more' },
  ];

  for (const { by, to } of ways) {
    it(`Given the pages ${by.join(', ')}, When somebody goes back, Then it leads to ${to}`, async () => {
      // Given
      const pages = by;

      // When
      const address = await backAfter(...pages);

      // Then
      expect(address).toBe(to);
    });
  }
});

describe('the tab of a page', () => {
  const tabs = {
    spending: ['spending', 'bank-file', 'shops'],
    budget: ['budget', 'envelope', 'share-out', 'no-such-page'],
    activity: ['activity', 'add', 'again', 'find', 'fix'],
    more: [
      ...['more', 'accounts', 'account', 'backup', 'share', 'password'],
      ...['bills', 'bill', 'ahead', 'year', 'split', 'check-file', 'import'],
      ...['history', 'changes', 'put-away', 'private', 'how', 'built'],
    ],
    none: ['home'],
  };

  for (const [tab, pages] of Object.entries(tabs)) {
    it(`Given the pages under ${tab}, When each one opens, Then they all belong to it`, async () => {
      // Given
      const { tabOf } = await import('./route');

      // When
      const found = pages.map((page) => tabOf(page));

      // Then
      expect(new Set(found)).toEqual(new Set([tab]));
    });
  }
});
