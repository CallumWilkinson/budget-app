import { screen } from '@testing-library/react';
import { fill, open, press, rows, serve } from './test-setup';

describe('spending report', () => {
  const months = [
    { month: '2026-11-01', spent: 5000 },
    { month: '2026-12-01', spent: 20049 },
  ];

  it('Given two months, When their spending is reported, Then each has its amount, its height and a link', async () => {
    // Given
    serve({ 'GET spending/2026-12': { months, envelopes: [] } });

    // When
    open('spending/2026-12');
    const bars = await screen.findAllByRole('listitem');

    // Then
    expect(
      bars.map((bar) => [
        bar.textContent,
        bar.querySelector<HTMLElement>('[style]')?.style.height,
        bar.querySelector('a')?.getAttribute('href'),
        bar.querySelector('[aria-current]') !== null,
      ]),
    ).toEqual([
      ['$50Nov', 'calc(24.9389% - 0.374083rem)', '#/spending/2026-11', false],
      ['$200Dec', 'calc(100% - 1.5rem)', '#/spending/2026-12', true],
    ]);
  });

  it('Given envelopes, When their spending is reported, Then each compares with the month before', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [],
        envelopes: [
          { id: 'e1', name: 'Rent', spent: 18000, spentMonthBefore: 17000 },
          { id: 'e2', name: 'Fun', spent: -500, spentMonthBefore: 0 },
        ],
      },
    });

    // When
    open('spending/2026-12');

    // Then
    expect(await rows()).toEqual([
      'Rent$180.00$170.00 in November 2026',
      'Fun-$5.00$0.00 in November 2026',
    ]);
  });

  it('Given pay and spending, When the month is reported, Then it says how much was kept', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        income: 245000,
        spent: 200000,
        months: [],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');
    await screen.findByText('Kept');

    // Then
    expect(document.querySelector('dl')).toHaveTextContent(
      'Came in$2,450.00Went out$2,000.00Kept$450.00',
    );
  });

  it('Given no spending, When it is reported, Then it says so', async () => {
    // Given
    serve({ 'GET spending/2026-12': { months, envelopes: [] } });

    // When
    open('spending/2026-12');

    // Then
    expect(
      await screen.findByText(
        'Nothing was spent this month or the one before.',
      ),
    ).toBeInTheDocument();
  });
});

describe('looking back', () => {
  const past = {
    accounts: [
      { id: 'a1', name: 'Everyday', balance: 5000 },
      { id: 'a2', name: 'Card', balance: -100 },
    ],
    budget: {
      unassigned: 3900,
      envelopes: [{ id: 'e1', name: 'Fun', left: 1000 }],
    },
  };

  it('Given a day, When it is looked at, Then accounts, envelopes and unassigned money show', async () => {
    // Given
    serve({ 'GET history/2026-12-05': past });

    // When
    open('history/2026-12-05');

    // Then
    expect(await rows()).toEqual([
      'Everyday$50.00',
      'Card-$1.00',
      'Fun$10.00',
      'Unassigned money$39.00',
    ]);
  });

  it('Given no day in the address, When it opens, Then it shows today', async () => {
    // Given
    serve({ 'GET history/2026-12-24': past });

    // When
    open('history');

    // Then
    expect(await screen.findByLabelText('Day')).toHaveValue('2026-12-24');
  });

  it('Given a day, When another is chosen, Then that one shows', async () => {
    // Given
    serve({
      'GET history/2026-12-05': past,
      'GET history/2026-12-04': { ...past, accounts: [] },
    });
    open('history/2026-12-05');

    // When
    await fill('Day', '2026-12-04');
    await press('Show');

    // Then
    expect(
      await screen.findByText('There were no accounts yet.'),
    ).toBeInTheDocument();
  });

  it('Given a day being shown, When another is typed but not shown yet, Then the balances still say which day they are for', async () => {
    // Given
    serve({ 'GET history/2026-12-05': past });
    open('history/2026-12-05');

    // When
    await fill('Day', '2026-12-04');

    // Then
    expect(
      await screen.findByText('The end of Sat, 5 Dec:'),
    ).toBeInTheDocument();
  });
});
