import { screen, within } from '@testing-library/react';
import { open, openBrowserEdition, serve } from './test-setup';

async function links(): Promise<(string | null)[]> {
  const main = await screen.findByRole('main');

  return within(main)
    .getAllByRole('link')
    .map((link) => link.getAttribute('href'));
}

const advanced = [
  ...['#/bills', '#/ahead', '#/year', '#/split', '#/check-file'],
  ...['#/history', '#/changes', '#/put-away'],
];

describe('the More page', () => {
  it('Given the edition without a server, When it opens, Then it leads to everything that isn’t under another tab', async () => {
    // Given
    serve({});

    // When
    openBrowserEdition('more');

    // Then
    expect(await links()).toEqual([
      '#/accounts',
      '#/backup',
      ...advanced,
      '#/private',
      '#/why',
      '#/how',
      '#/built',
    ]);
  });

  it('Given a server that keeps the budget, When it opens, Then it also leads to sharing and the password, and the spreadsheet is a file', async () => {
    // Given
    serve({});

    // When
    open('more');
    await screen.findByText('Sign out');

    // Then
    expect(await links()).toEqual([
      '#/accounts',
      '#/share',
      ...advanced,
      '/api/entries/export',
      '#/how',
      '#/built',
      '#/password',
    ]);
  });

  it('Given a page that is listed there, When it opens, Then the More tab is lit', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('accounts');

    // Then
    expect(
      await screen.findByRole('link', { current: true }),
    ).toHaveAccessibleName('More');
  });

  it('Given two accounts, When a bank file is checked line by line, Then it asks which one the file is from', async () => {
    // Given
    serve({
      'GET accounts': [
        { id: 'a1', name: 'Everyday' },
        { id: 'a2', name: 'Savings' },
      ],
    });

    // When
    open('check-file');
    await screen.findByText('Savings');

    // Then
    expect((await links()).slice(1)).toEqual(['#/import/a1', '#/import/a2']);
  });

  it('Given no account, When a bank file is checked line by line, Then it leads to adding one', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('check-file');

    // Then
    expect(await screen.findByText('Add an account first')).toHaveAttribute(
      'href',
      '#/accounts',
    );
  });

  const others = [
    ...['envelope/e1', 'share-out', 'bank-file', 'shops', 'add', 'find'],
    ...['fix/2026-12/s1', 'again/2026-12/s1', 'accounts', 'account/a1'],
    ...['backup', 'share', 'password', 'bills', 'bill/b1/2026-12-01', 'ahead'],
    ...['year', 'split', 'check-file', 'import/a1', 'history', 'changes'],
    ...['put-away', 'how', 'built'],
  ];

  for (const page of others) {
    it(`Given the page ${page}, When it opens, Then there is a way back`, async () => {
      // Given
      serve({});

      // When
      open(page);

      // Then
      expect(await screen.findByText('‹ Back')).toBeInTheDocument();
    });
  }

  it('Given somebody came from Activity, When they go back, Then Activity opens again', async () => {
    // Given
    serve({});
    open('activity');
    (await screen.findByText('Find an entry from any month')).click();
    const back = await screen.findByText('‹ Back');

    // When
    back.click();

    // Then
    expect(
      await screen.findByText('Nothing recorded this month.'),
    ).toBeInTheDocument();
  });
});
