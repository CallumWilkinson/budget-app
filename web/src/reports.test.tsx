import { screen } from '@testing-library/react';
import { goTo } from './route';
import { appears, fill, open, press, rows, serve } from './test-setup';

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

  it('Given $1,799.99 and $600 a month usually, When the month is reported, Then the money lasts two whole months', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [{ month: '2026-11-01', total: 60000 }, ...months.slice(1)],
        balances: [{ month: '2026-12-01', total: 179999 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');

    // Then
    expect(await screen.findByText(/^You usually/)).toHaveTextContent(
      'You usually spend about $600.00 a month. With nothing more coming in, this money lasts about 2 months.',
    );
  });

  it('Given less than two months of money, When the month is reported, Then it lasts so many weeks', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [{ month: '2026-11-01', total: 130000 }, ...months.slice(1)],
        balances: [{ month: '2026-12-01', total: 150000 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');

    // Then
    expect(await screen.findByText(/^You usually/)).toHaveTextContent(
      /lasts about 5 weeks\.$/,
    );
  });

  it('Given a month that is over, When it is reported, Then only the ones before it are usual', async () => {
    // Given
    serve({
      'GET spending/2026-11': {
        months: [
          { month: '2026-10-01', total: 52000 },
          { month: '2026-11-01', total: 90000 },
        ],
        balances: [{ month: '2026-11-01', total: 12000 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-11');

    // Then
    expect(await screen.findByText(/^You usually/)).toHaveTextContent(
      'You usually spend about $520.00 a month. With nothing more coming in, this money lasts about 1 week.',
    );
  });

  it('Given less than a week of money, When the month is reported, Then it doesn’t say how long it lasts', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [{ month: '2026-11-01', total: 52000 }, ...months.slice(1)],
        balances: [{ month: '2026-12-01', total: 11999 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');
    await screen.findByText('In all accounts after each month');

    // Then
    expect(screen.queryByText(/^You usually/)).toBeNull();
  });

  it('Given accounts that owe money, When the month is reported, Then it doesn’t say how long they last', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months,
        balances: [{ month: '2026-12-01', total: -12000 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');
    await screen.findByText('In all accounts after each month');

    // Then
    expect(screen.queryByText(/^You usually/)).toBeNull();
  });

  it('Given nothing spent before this month, When the month is reported, Then it doesn’t say how long the money lasts', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [{ month: '2026-11-01', total: 0 }, ...months.slice(1)],
        balances: [{ month: '2026-12-01', total: 12000 }],
        envelopes: [],
      },
    });

    // When
    open('spending/2026-12');
    await screen.findByText('In all accounts after each month');

    // Then
    expect(screen.queryByText(/^You usually/)).toBeNull();
  });

  it('Given a month that isn’t over, When it is reported, Then it says what had gone out by the same day last month, after refunds', async () => {
    // Given
    const entry = (date: string, amount: number, kind = 'Spending') => ({
      id: date + kind,
      description: '',
      date,
      amount,
      kind,
    });
    serve({
      'GET spending/2026-12': { months, balances: [], envelopes: [] },
      'GET entries/2026-11': [
        entry('2026-11-25', 90000),
        entry('2026-11-24', 5000),
        entry('2026-11-02', 2000),
        entry('2026-11-02', 500, 'Refund'),
        entry('2026-11-02', 70000, 'Income'),
      ],
    });

    // When
    open('spending/2026-12');

    // Then
    expect(
      await screen.findByText('By this day last month, $65.00 had gone out.'),
    ).toBeInTheDocument();
  });

  it('Given a month that is over, When it is reported, Then it isn’t compared by the day', async () => {
    // Given
    serve({
      'GET spending/2026-11': { months, balances: [], envelopes: [] },
      'GET entries/2026-10': [
        {
          id: 'x',
          description: '',
          date: '2026-10-02',
          amount: 1,
          kind: 'Spending',
        },
      ],
    });

    // When
    open('spending/2026-11');

    // Then
    expect(await appears(/By this day/)).toBe(false);
  });

  it('Given nothing had gone out by this day last month, When the month is reported, Then there is nothing to compare', async () => {
    // Given
    serve({
      'GET spending/2026-12': { months, balances: [], envelopes: [] },
      'GET entries/2026-11': [
        {
          id: 'x',
          description: '',
          date: '2026-11-25',
          amount: 1,
          kind: 'Spending',
        },
      ],
    });

    // When
    open('spending/2026-12');

    // Then
    expect(await appears(/By this day/)).toBe(false);
  });

  it('Given a month of entries, When it is reported, Then the five things that cost the most show, less refunds', async () => {
    // Given
    const entry = (
      description: string,
      amount: number,
      kind = 'Spending',
      index = 0,
    ) => ({ id: description + String(index), kind, description, amount });
    serve({
      'GET spending/2026-12': { months, balances: [], envelopes: [] },
      'GET entries/2026-12': [
        entry('Coles 0412', 5000),
        entry('COLES-0398', 2500),
        entry('Coles', 500, 'Refund'),
        entry('Fuel', 6000),
        entry('Rent', 200000),
        entry('Pay', 900000, 'Income'),
        entry('To savings', 900000, 'Transfer'),
        entry('', 900000),
        entry('0412', 900000),
        entry('Shoes', 900),
        entry('Shoes', 900, 'Refund'),
        entry('Tea Shop', 4000),
        entry('Teas Hop', 3500),
        entry('7-Eleven', 3000),
        entry('Tea', 100),
      ],
    });

    // When
    open('spending/2026-12');
    const heading = await screen.findByText('Most spent on');

    // Then
    expect(
      [...(heading.parentElement?.querySelectorAll('a') ?? [])].map((each) => [
        each.textContent,
        each.getAttribute('href'),
      ]),
    ).toEqual([
      ['Rent$2,000.001 entry', '#/find/Rent'],
      ['Coles 0412$70.003 entries', '#/find/Coles'],
      ['Fuel$60.001 entry', '#/find/Fuel'],
      ['Tea Shop$40.001 entry', '#/find/Shop'],
      ['Teas Hop$35.001 entry', '#/find/Teas'],
    ]);
  });

  it('Given more refunded than spent on something, When the month is reported, Then it isn’t listed', async () => {
    // Given
    serve({
      'GET spending/2026-12': { months, balances: [], envelopes: [] },
      'GET entries/2026-12': [
        { id: 'r', kind: 'Refund', description: 'Shoes', amount: 900 },
        { id: 's', kind: 'Spending', description: 'Tea', amount: 100 },
      ],
    });

    // When
    open('spending/2026-12');
    const heading = await screen.findByText('Most spent on');

    // Then
    expect(heading.nextSibling).toHaveTextContent(/^Tea\$1\.001 entry$/);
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

  it('Given envelopes, When their spending is reported, Then they come before the chart of each month', async () => {
    // Given
    const rent = { id: 'e1', name: 'Rent', spent: 18000, spentBefore: 0 };
    serve({
      'GET spending/2026-12': { months, balances: [], envelopes: [rent] },
    });

    // When
    open('spending/2026-12');
    const row = await screen.findByText('Rent');

    // Then
    expect(
      row.compareDocumentPosition(screen.getByText('Spent each month')),
    ).toBe(Node.DOCUMENT_POSITION_FOLLOWING);
  });

  it('Given envelopes, When their spending is reported, Then each compares with the month before', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [],
        balances: [],
        envelopes: [
          { id: 'e1', name: 'Rent', spent: 18000, spentBefore: 17000 },
          { id: 'e2', name: 'Fun', spent: -500, spentBefore: 0 },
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

  it('Given envelopes, When their spending is reported, Then the most spent fills its bar and a refund leaves its bar empty', async () => {
    // Given
    serve({
      'GET spending/2026-12': {
        months: [],
        balances: [],
        envelopes: [
          { id: 'e1', name: 'Rent', spent: 18000, spentBefore: 0 },
          { id: 'e2', name: 'Fun', spent: -500, spentBefore: 0 },
        ],
      },
    });

    // When
    open('spending/2026-12');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('progress')].map(({ max, value }) => [
        value,
        max,
      ]),
    ).toEqual([
      [18000, 18000],
      [0, 18000],
    ]);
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

describe('a whole year', () => {
  it('Given a year of spending, When it is reported, Then each envelope compares with the year before', async () => {
    // Given
    serve({
      'GET years/2026-12': {
        envelopes: [
          { id: 'e1', name: 'Rent', spent: 180000, spentBefore: 170000 },
        ],
      },
    });

    // When
    open('year/2026-12');

    // Then
    expect(await rows()).toEqual(['Rent$1,800.00$1,700.00 the year before']);
  });

  it('Given pay and spending, When the year is reported, Then it says how much was kept', async () => {
    // Given
    const report = { income: 245000, spent: 200000, envelopes: [] };
    serve({ 'GET years/2026-12': report });

    // When
    open('year/2026-12');
    await screen.findByText('Kept');

    // Then
    expect(document.querySelector('main')).toHaveTextContent(
      'The year from the start of January 2026 to the end of December 2026.Came in$2,450.00Went out$2,000.00Kept$450.00Nothing was spent this year or the one before.',
    );
  });

  it('Given a year, When it opens, Then the arrows go a year back and forward', async () => {
    // Given
    serve({ 'GET years/2026-12': { envelopes: [] } });

    // When
    open('year/2026-12');
    await screen.findByText('Kept');

    // Then
    expect(
      [...document.querySelectorAll('.month a')].map((link) =>
        link.getAttribute('href'),
      ),
    ).toEqual(['#/year/2025-12', '#/year/2027-12']);
  });

  it('Given December, When the last financial year is offered, Then it ended this June', async () => {
    // Given
    serve({ 'GET years/2026-12': { envelopes: [] } });

    // When
    open('year/2026-12');

    // Then
    expect(await screen.findByText('Last financial year')).toHaveAttribute(
      'href',
      '#/year/2026-06',
    );
  });

  it('Given June, When the last financial year is offered, Then it ended a year ago, because this one isn’t over', async () => {
    // Given
    vi.setSystemTime('2026-06-30T02:00:00Z');
    serve({ 'GET years/2026-06': { envelopes: [] } });

    // When
    open('year/2026-06');

    // Then
    expect(await screen.findByText('Last financial year')).toHaveAttribute(
      'href',
      '#/year/2025-06',
    );
  });
});

describe('what changed', () => {
  function changes(count: number) {
    return Array.from({ length: count }, (_, index) => ({
      number: count - index,
      savedAt: '2026-12-23T20:48:00.123+00:00',
      text: `Closed account ${String(count - index)}`,
      by: ['sam@example.com', 'kim@example.com', null][index] ?? null,
    }));
  }

  it('Given changes late in the UTC day, When they are listed, Then each shows the time in Melbourne and which of the two people did it, if known', async () => {
    // Given
    serve({ 'GET changes': changes(3) });

    // When
    open('changes');

    // Then
    expect(await rows()).toEqual([
      'Closed account 3Thu, 24 Dec, 7:48 am · sam@example.com',
      'Closed account 2Thu, 24 Dec, 7:48 am · kim@example.com',
      'Closed account 1Thu, 24 Dec, 7:48 am',
    ]);
  });

  it('Given only one person, When changes are listed, Then it doesn’t repeat who they are', async () => {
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
