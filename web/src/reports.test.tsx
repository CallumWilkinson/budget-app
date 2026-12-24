import { screen } from '@testing-library/react';
import { goTo } from './route';
import { fill, open, press, rows, serve } from './test-setup';

describe('spending report', () => {
  const months = [
    { month: '2026-11-01', total: 5000 },
    { month: '2026-12-01', total: 20049 },
  ];

  it('Given two months, When their spending is reported, Then each has its amount, its height and a link', async () => {
    // Given
    serve({ 'GET spending/2026-12': { months, balances: [], envelopes: [] } });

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

  it('Given accounts that once owed money, When the month is reported, Then their total at the end of each month shows', async () => {
    // Given
    const balances = [
      { month: '2026-11-01', total: -25000 },
      { month: '2026-12-01', total: 100000 },
    ];
    serve({
      'GET spending/2026-12': { months: [], balances, envelopes: [] },
    });

    // When
    open('spending/2026-12');
    const heading = await screen.findByText('In all accounts after each month');

    // Then
    expect(
      [
        ...(heading.parentElement?.querySelectorAll<HTMLElement>('li') ?? []),
      ].map((bar) => [
        bar.textContent,
        bar.querySelector<HTMLElement>('[style]')?.style.height,
      ]),
    ).toEqual([
      ['-$250Nov', 'calc(0% + 0rem)'],
      ['$1,000Dec', 'calc(100% - 1.5rem)'],
    ]);
  });

  it('Given spending from an envelope, When it opens, Then each month links to its own page', async () => {
    // Given
    serve({
      'GET budget/2026-12': {
        envelopes: [{ id: 'e1', name: 'Food', isArchived: true }],
      },
      'GET spending/2026-12/e1': months,
    });

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(
      await screen.findByRole('link', { name: '$50 Nov' }),
    ).toHaveAttribute('href', '#/envelope/e1/2026-11');
  });

  it('Given an envelope first used in October, When it opens in December, Then the usual month is the average of October and November', async () => {
    // Given
    serve({
      'GET budget/2026-12': {
        envelopes: [{ id: 'e1', name: 'Food', isArchived: true }],
      },
      'GET spending/2026-12/e1': [
        { month: '2026-09-01', total: 0 },
        { month: '2026-10-01', total: 10001 },
        { month: '2026-11-01', total: 5000 },
        { month: '2026-12-01', total: 90000 },
      ],
    });

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(await screen.findByText(/^You usually/)).toHaveTextContent(
      'You usually spend about $75.01 a month.',
    );
  });

  it('Given a refund before the first spending, When next month opens, Then neither the refund nor this unfinished month counts', async () => {
    // Given
    serve({
      'GET budget/2027-01': {
        envelopes: [{ id: 'e1', name: 'Food', isArchived: true }],
      },
      'GET entries/2027-01': [],
      'GET spending/2027-01/e1': [
        { month: '2026-10-01', total: -3000 },
        { month: '2026-11-01', total: 6000 },
        { month: '2026-12-01', total: 100 },
        { month: '2027-01-01', total: 0 },
      ],
    });

    // When
    open('envelope/e1/2027-01');

    // Then
    expect(await screen.findByText(/^You usually/)).toHaveTextContent(
      'You usually spend about $60.00 a month.',
    );
  });

  it('Given an envelope first used this month, When it opens, Then nothing is usual yet', async () => {
    // Given
    serve({
      'GET budget/2026-12': {
        envelopes: [{ id: 'e1', name: 'Food', isArchived: true }],
      },
      'GET spending/2026-12/e1': [
        { month: '2026-11-01', total: 0 },
        { month: '2026-12-01', total: 90000 },
      ],
    });

    // When
    open('envelope/e1/2026-12');
    await screen.findByText('Spent each month');

    // Then
    expect(screen.queryByText(/^You usually/)).toBeNull();
  });

  it('Given an amount typed for one month, When another month opens, Then it isn’t kept', async () => {
    // Given
    const food = {
      envelopes: [{ id: 'e1', name: 'Food', isArchived: false }],
    };
    serve({
      'GET budget/2026-11': food,
      'GET budget/2026-12': food,
      'GET spending/2026-11/e1': months,
      'GET spending/2026-12/e1': months,
      'GET entries/2026-11': [],
    });
    open('envelope/e1/2026-11');
    await screen.findByText('In November 2026');
    goTo('envelope/e1/2026-12');
    await screen.findByText('In December 2026');
    await fill('Amount to put in', '50');

    // When
    goTo('envelope/e1/2026-11');
    await screen.findByText('In November 2026');

    // Then
    expect(screen.getByLabelText('Amount to put in')).toHaveValue('');
  });

  it('Given an envelope that was never used, When it opens, Then there are no empty bars', async () => {
    // Given
    serve({
      'GET budget/2026-12': {
        envelopes: [{ id: 'e1', name: 'Food', isArchived: true }],
      },
      'GET spending/2026-12/e1': [{ month: '2026-12-01', total: 0 }],
    });

    // When
    open('envelope/e1/2026-12');
    await screen.findByText('Nothing recorded this month.');

    // Then
    expect(screen.queryByText('Spent each month')).toBeNull();
  });

  it('Given envelopes, When their spending is reported, Then each compares with the month before', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [],
        balances: [],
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
        balances: [],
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
    serve({ 'GET spending/2026-12': { months, balances: [], envelopes: [] } });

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

describe('what changed', () => {
  function changes(count: number) {
    return Array.from({ length: count }, (_, index) => ({
      number: count - index,
      savedAt: '2026-12-23T20:48:00.123+00:00',
      text: `Closed account ${String(count - index)}`,
    }));
  }

  it('Given a change late in the UTC day, When changes are listed, Then it shows with the time in Melbourne', async () => {
    // Given
    serve({ 'GET changes': changes(1) });

    // When
    open('changes');

    // Then
    expect(await rows()).toEqual(['Closed account 1Thu, 24 Dec, 7:48 am']);
  });

  it('Given as many changes as the server sends, When they are listed, Then it says that there may be more', async () => {
    // Given
    serve({ 'GET changes': changes(200) });

    // When
    open('changes');

    // Then
    expect(await screen.findByText('Only the newest 200 show.')).toBeVisible();
  });

  it('Given fewer changes, When they are listed, Then it doesn’t say that there are more', async () => {
    // Given
    serve({ 'GET changes': changes(199) });

    // When
    open('changes');
    await rows();

    // Then
    expect(screen.queryByText(/^Only/)).toBeNull();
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
