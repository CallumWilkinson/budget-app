import { fireEvent, screen } from '@testing-library/react';
import { goTo } from './route';
import { fill, open, press, rows, saved, serve } from './test-setup';

const groceries = {
  id: 'e1',
  name: 'Groceries',
  carriedOver: 1000,
  assigned: 5000,
  spent: 2550,
  left: 3450,
  canTake: 3450,
  goal: 0,
  goalBy: null,
  needs: 0,
  group: '',
  note: '',
  isPinned: false,
  isArchived: false,
};
const fun = {
  ...groceries,
  id: 'e2',
  name: 'Fun',
  carriedOver: 0,
  assigned: 1000,
  spent: 4000,
  left: -3000,
  canTake: -3000,
};
const old = { ...groceries, id: 'e3', name: 'Old', isArchived: true };
const startFrom = { id: 'a1', name: 'Everyday', lastDay: '2026-12-20' };

function budget(changes: object) {
  return {
    'GET accounts': [{ id: 'a1' }],
    'GET budget/2026-12': {
      unassigned: 10000,
      canAssign: 10000,
      sameAsLastMonth: 0,
      neededForGoals: 0,
      envelopes: [groceries, fun, old],
      ...changes,
    },
  };
}

function greenButtons(): (string | null)[] {
  return [
    ...document.querySelectorAll(
      'main .button:not(.link), main button:not(.link)',
    ),
  ]
    .filter((each) => !each.closest('details'))
    .map((each) => each.textContent);
}

describe('the month’s budget', () => {
  it('Given an empty budget, When it opens, Then adding a bank file is the only green button', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('budget');
    await screen.findByText('Start with a bank file');

    // Then
    expect(greenButtons()).toEqual(['Add a bank file']);
  });

  it('Given an empty budget, When example money is asked for, Then that is sent', async () => {
    // Given
    const sent = serve({ 'GET accounts': [] });
    open();

    // When
    await press('Try it with example money');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual(['examples']);
  });

  it('Given a bank file that nobody gave a balance for, When the budget opens, Then it asks for the balance on its last day', async () => {
    // Given
    serve(budget({ startFrom }));

    // When
    open('budget');

    // Then
    expect(await screen.findByText(/What did your bank say/)).toHaveTextContent(
      'What did your bank say was in Everyday at the end of Sun, 20 Dec?',
    );
  });

  it('Given a bank file that nobody gave a balance for, When the budget opens, Then no envelope looks overspent', async () => {
    // Given
    serve(budget({ startFrom }));

    // When
    open('budget');

    // Then
    expect(await screen.findByText('Overspent')).not.toBeVisible();
  });

  it('Given a card’s bank file, When what it owes is typed, Then the budget starts from that', async () => {
    // Given
    const sent = serve(budget({ startFrom }));
    open('budget');

    // When
    await fill('This account', 'yes');
    await fill('How much', '250.50');
    await press('Start my budget');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'accounts/a1/start',
        body: { balance: -25050, lastDay: '2026-12-20' },
      },
    ]);
  });

  it('Given two envelopes, When amounts are typed, Then what is left to share out follows', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '$60.5');
    await fill('Fun, has -$30.00', '3');

    // Then
    expect(
      screen.getByText('left to share out').previousSibling,
    ).toHaveTextContent(/^\$36\.50$/);
  });

  it('Given $100, When more is typed, Then it says so', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '100.01');

    // Then
    expect(
      screen.getByText('more than you have').previousSibling,
    ).toHaveTextContent('-$0.01');
  });

  it('Given three envelopes, When one is filled in, Then only that one gets money', async () => {
    // Given
    const more = { ...groceries, id: 'e4', name: 'Rent' };
    const sent = serve(budget({ envelopes: [groceries, fun, more] }));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '60');
    await fill('Fun, has -$30.00', ' ');
    await press('Put it in');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'budget/2026-12/assign-many',
        body: { envelopes: [{ envelopeId: 'e1', amount: 6000 }] },
      },
    ]);
  });

  it('Given money that was shared out, When it is saved, Then the budget opens', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '60');
    await press('Put it in');

    // Then
    expect(
      await screen.findByRole('link', { name: 'Share it out' }),
    ).toHaveAttribute('href', '#/share-out/2026-12');
  });

  it('Given a comma where the cents go, When it is saved, Then it says which envelope is wrong', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Fun, has -$30.00', '12,50');
    await press('Put it in');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Fun: enter an amount such as 12.50.',
    );
  });

  it('Given an amount below zero, When it is typed, Then it doesn’t count', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '-5');

    // Then
    expect(screen.getByRole('status')).toHaveTextContent(
      '$100.00left to share out',
    );
  });

  it('Given $0 for an envelope, When it is saved, Then it is refused by name', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Fun, has -$30.00', '0');
    await press('Put it in');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Fun: enter an amount such as 12.50.',
    );
  });

  it('Given an amount typed for one month, When another month opens, Then its boxes are empty', async () => {
    // Given
    serve({
      ...budget({}),
      'GET budget/2026-11': { canAssign: 100, envelopes: [groceries] },
    });
    open('share-out/2026-11');
    await screen.findByLabelText('Groceries, has $34.50');
    goTo('share-out/2026-12');
    await screen.findByLabelText('Fun, has -$30.00');
    await fill('Groceries, has $34.50', '7');

    // When
    goTo('share-out/2026-11');
    await screen.findByText('Share out money for November 2026');

    // Then
    expect(screen.getByLabelText('Groceries, has $34.50')).toHaveValue('');
  });

  it('Given an amount that isn’t one yet, When it is typed, Then it doesn’t count', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await fill('Groceries, has $34.50', '12,50');

    // Then
    expect(screen.getByRole('status')).toHaveTextContent(
      '$100.00left to share out',
    );
  });

  it('Given nothing typed, When it is saved, Then it asks for an amount', async () => {
    // Given
    serve(budget({}));
    open('share-out/2026-12');

    // When
    await press('Put it in');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Type an amount for at least one envelope.',
    );
  });

  it('Given groups, a goal and an archived envelope, When money is shared out, Then only envelopes in use show, by group', async () => {
    // Given
    const rent = { ...groceries, id: 'e4', name: 'Rent', group: 'Home' };
    serve(budget({ envelopes: [{ ...groceries, needs: 500 }, rent, old] }));

    // When
    open('share-out/2026-12');
    await screen.findByText('Home');

    // Then
    expect(
      screen
        .getAllByRole('group')
        .filter((each) => each.className === 'group')
        .map((each) => each.textContent),
    ).toEqual([
      'HomeRent, has $34.50',
      'OtherGroceries, has $34.50, needs $5.00',
    ]);
  });

  it('Given an old month, When money is shared out, Then its missed goals don’t show and neither does a heading', async () => {
    // Given
    serve({
      ...budget({}),
      'GET budget/2026-11': {
        canAssign: 100,
        envelopes: [{ ...groceries, needs: 500 }],
      },
    });

    // When
    open('share-out/2026-11');
    await screen.findByText('left to share out');

    // Then
    expect(
      screen.getAllByRole('group').find((each) => each.className === 'group')
        ?.textContent,
    ).toBe('Groceries, has $34.50');
  });

  it('Given nothing to assign, When the budget opens, Then there is nothing to share out', async () => {
    // Given
    serve(budget({ canAssign: 0 }));

    // When
    open();
    await screen.findByRole('link', { name: /^Groceries/ });

    // Then
    expect(screen.queryByText('Share it out')).toBeNull();
  });

  it('Given goals, When they are listed, Then the one to reach first is at the top and each says how far along it is', async () => {
    // Given
    const goal = { ...groceries, goal: 10000 };
    serve(
      budget({
        envelopes: [
          { ...goal, name: 'Monthly', assigned: 2900, needs: 7100 },
          { ...goal, name: 'Later', id: 'l', goalBy: '2027-06-01' },
          {
            ...goal,
            name: 'Sooner',
            id: 's',
            goalBy: '2027-01-01',
            left: 9999,
            needs: 1,
          },
          {
            ...goal,
            name: 'Passed',
            id: 'p',
            goalBy: '2027-08-01',
            left: 20000,
          },
          { ...goal, name: 'Short', id: 'm', assigned: -1, needs: 10001 },
          { ...groceries, name: 'No goal', id: 'n' },
          { ...goal, name: 'Archived', id: 'a', isArchived: true },
        ],
      }),
    );

    // When
    open('goals');

    // Then
    expect(await rows()).toEqual([
      'Sooner99%$99.99 of $100.00 by January 2027$0.01 to go this month',
      'Later34%$34.50 of $100.00 by June 2027',
      'Passed100%$200.00 of $100.00 by August 2027',
      'Monthly29%$29.00 of $100.00 this month$71.00 to go this month',
      'Short0%$0.00 of $100.00 this month$100.01 to go this month',
    ]);
  });

  it('Given no goals, When they are opened, Then it says how to set one', async () => {
    // Given
    serve(budget({}));

    // When
    open('goals');

    // Then
    expect(
      await screen.findByText(/^No envelope has a goal yet/),
    ).toBeVisible();
  });

  it('Given no envelopes, When some of the usual ones are unticked, Then only the others are created', async () => {
    // Given
    const sent = serve(budget({ envelopes: [] }));
    open();
    await screen.findByLabelText('Rent or mortgage');

    // When
    for (const name of ['Rent or mortgage', 'Electricity', 'Groceries']) {
      fireEvent.click(screen.getByLabelText(name));
    }
    await press('Create these envelopes');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'envelopes/many',
        body: {
          envelopes: [
            { name: 'Phone and internet', group: 'Home' },
            { name: 'Transport', group: 'Day to day' },
            { name: 'Eating out', group: 'Day to day' },
            { name: 'Emergency fund', group: 'Savings' },
            { name: 'Holiday', group: 'Savings' },
          ],
        },
      },
    ]);
  });

  it('Given no envelopes, When every usual one is unticked, Then it asks for at least one', async () => {
    // Given
    serve(budget({ envelopes: [] }));
    open();
    await screen.findByLabelText('Rent or mortgage');

    // When
    for (const box of screen.getAllByRole('checkbox')) {
      fireEvent.click(box);
    }
    await press('Create these envelopes');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Tick at least one.',
    );
  });

  it('Given example money, When it is cleared, Then that is sent', async () => {
    // Given
    const sent = serve(budget({ isExample: true }));
    open('budget/2026-12');

    // When
    await press('Clear it and start my own');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual([
      'examples/clear',
    ]);
  });

  it('Given their own money, When the budget opens, Then it can’t be cleared', async () => {
    // Given
    serve(budget({ isExample: false }));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(screen.queryByText('This is example money')).toBeNull();
  });

  it('Given no accounts, When the budget opens, Then it leads to adding one', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('budget/2026-12');

    // Then
    expect(
      await screen.findByRole('link', { name: 'add an account' }),
    ).toHaveAttribute('href', '#/accounts');
  });

  it('Given a new month, When it gets the same as last month, Then that is sent', async () => {
    // Given
    const sent = serve(budget({ sameAsLastMonth: 6000 }));
    open('budget/2026-12');

    // When
    await press('Assign $60.00, the same as last month');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual([
      'budget/2026-12/same-as-last-month',
    ]);
  });

  it('Given nothing to copy from last month, When the budget opens, Then it doesn’t offer to', async () => {
    // Given
    serve(budget({}));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(
      screen.queryByRole('button', { name: /last month/ }),
    ).not.toBeInTheDocument();
  });

  it('Given two overspent envelopes, When they are covered, Then that is sent', async () => {
    // Given
    const sent = serve(
      budget({
        canAssign: 3500,
        envelopes: [groceries, fun, { ...fun, id: 'e4', left: -500 }],
      }),
    );
    open('budget/2026-12');

    // When
    await press('Cover $35.00 of overspending');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual([
      'budget/2026-12/cover-overspending',
    ]);
  });

  it('Given less money than was overspent, When the budget opens, Then covering it isn’t offered', async () => {
    // Given
    serve(budget({ canAssign: 2999 }));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(screen.queryByText(/of overspending/)).toBeNull();
  });

  it('Given nothing overspent, When the budget opens, Then there is nothing to cover', async () => {
    // Given
    serve(budget({ envelopes: [groceries] }));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(screen.queryByText(/of overspending/)).toBeNull();
  });

  it('Given an overspent envelope last month, When that month opens, Then covering it isn’t offered, because this month carries it', async () => {
    // Given
    const december = budget({});
    serve({
      ...december,
      'GET budget/2026-11': december['GET budget/2026-12'],
    });

    // When
    open('budget/2026-11');
    await rows();

    // Then
    expect(screen.queryByText(/of overspending/)).toBeNull();
  });

  it('Given goals not reached yet, When they are filled, Then that is sent', async () => {
    // Given
    const sent = serve(budget({ neededForGoals: 1500, sameAsLastMonth: 6000 }));
    open('budget/2026-12');

    // When
    await press('Assign $15.00 for every goal');

    // Then
    expect((await saved(sent)).map(({ path }) => path)).toEqual([
      'budget/2026-12/goals',
    ]);
  });

  it('Given goals not reached yet, When the budget opens, Then goals are the only way offered to fill it', async () => {
    // Given
    serve(budget({ neededForGoals: 1500, sameAsLastMonth: 6000 }));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(
      screen
        .getAllByRole('button', { name: /^Assign/ })
        .map((button) => button.textContent),
    ).toEqual(['Assign $15.00 for every goal']);
  });

  it('Given goals not reached yet, When the budget opens, Then each envelope says what is missing', async () => {
    // Given
    serve(
      budget({
        neededForGoals: 1500,
        envelopes: [
          { ...groceries, needs: 1000 },
          { ...fun, needs: 500 },
          { ...groceries, id: 'e4', name: 'Rent' },
        ],
      }),
    );

    // When
    open('budget/2026-12');

    // Then
    expect(await rows()).toEqual([
      'Groceries$34.50$25.50 spent of $60.00$10.00 to go',
      'Fun-$30.00$40.00 spent of $10.00Overspent · $5.00 to go',
      'Rent$34.50$25.50 spent of $60.00',
    ]);
  });

  it('Given an old month that missed a goal, When it opens, Then nothing asks for money', async () => {
    // Given
    const missed = budget({
      neededForGoals: 1000,
      envelopes: [{ ...groceries, needs: 1000 }],
    });
    serve({ ...missed, 'GET budget/2026-11': missed['GET budget/2026-12'] });

    // When
    open('budget/2026-11');
    await rows();

    // Then
    expect(screen.queryByText(/goal|to go/)).not.toBeInTheDocument();
  });

  const steps = [
    {
      when: 'something overspent, a goal and last month',
      changes: { canAssign: 5000, neededForGoals: 1500, sameAsLastMonth: 6000 },
      green: 'Cover $30.00 of overspending',
    },
    {
      when: 'something overspent and last month',
      changes: { sameAsLastMonth: 6000 },
      green: 'Cover $30.00 of overspending',
    },
    {
      when: 'a goal that there isn’t enough for',
      changes: { envelopes: [groceries, old], neededForGoals: 10001 },
      green: 'Share it out',
    },
    {
      when: 'more last month than there is now',
      changes: { envelopes: [groceries, old], sameAsLastMonth: 10001 },
      green: 'Share it out',
    },
    {
      when: 'a goal and last month',
      changes: {
        envelopes: [groceries, old],
        neededForGoals: 1500,
        sameAsLastMonth: 6000,
      },
      green: 'Assign $15.00 for every goal',
    },
    {
      when: 'last month',
      changes: { envelopes: [groceries, old], sameAsLastMonth: 6000 },
      green: 'Assign $60.00, the same as last month',
    },
    {
      when: 'money to share out',
      changes: { envelopes: [groceries, old] },
      green: 'Share it out',
    },
  ];

  for (const { when, changes, green } of steps) {
    it(`Given ${when}, When the budget opens, Then “${green}” is the only green button`, async () => {
      // Given
      serve(budget(changes));

      // When
      open('budget');
      await screen.findByText('Share it out');

      // Then
      expect(greenButtons()).toEqual([green]);
    });
  }

  it('Given one envelope and not enough for its goal, When the budget opens, Then no button is green', async () => {
    // Given
    const changes = { envelopes: [groceries], neededForGoals: 10001 };
    serve(budget(changes));

    // When
    open('budget');
    await screen.findByText('Assign $100.01 for every goal');

    // Then
    expect(greenButtons()).toEqual([]);
  });

  it('Given envelopes, When the budget opens, Then each shows what is left and overspending stands out', async () => {
    // Given
    serve(budget({}));

    // When
    open('budget/2026-12');

    // Then
    expect(await rows()).toEqual([
      'Groceries$34.50$25.50 spent of $60.00',
      'Fun-$30.00$40.00 spent of $10.00Overspent',
      'Old$34.50$25.50 spent of $60.00',
    ]);
  });

  it('Given an envelope that started the month short, When the budget opens, Then it only says what was spent', async () => {
    // Given
    serve(budget({ envelopes: [{ ...fun, carriedOver: -9000, assigned: 0 }] }));

    // When
    open('budget/2026-12');

    // Then
    expect(await rows()).toEqual(['Fun-$30.00$40.00 spentOverspent']);
  });

  it('Given envelopes, When the budget opens, Then the bars show how much of each is spent', async () => {
    // Given
    serve(
      budget({
        envelopes: [
          groceries,
          fun,
          { ...groceries, id: 'e4', carriedOver: 0, assigned: 0, spent: -500 },
        ],
      }),
    );

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('progress')].map((bar) => [
        bar.value,
        bar.max,
      ]),
    ).toEqual([
      [2550, 6000],
      [4000, 4000],
      [0, 1],
    ]);
  });

  it('Given an envelope, When it is tapped, Then it opens for the same month', async () => {
    // Given
    serve(budget({ envelopes: [groceries] }));

    // When
    open('budget/2026-12');

    // Then
    expect(
      await screen.findByRole('link', { name: /Groceries/ }),
    ).toHaveAttribute('href', '#/envelope/e1/2026-12');
  });

  it('Given unassigned money, When the budget opens, Then it is ready to assign', async () => {
    // Given
    serve(budget({}));

    // When
    open('budget/2026-12');
    const label = await screen.findByText('ready to assign');

    // Then
    expect(label.parentElement).toHaveTextContent(/^\$100\.00ready to assign$/);
  });

  it('Given money that a later month uses, When the budget opens, Then it says how much is set aside', async () => {
    // Given
    serve(budget({ unassigned: 12500 }));

    // When
    open('budget/2026-12');
    const label = await screen.findByText('ready to assign');

    // Then
    expect(label.parentElement).toHaveTextContent(
      '$100.00ready to assign$25.00 more is set aside for later months',
    );
  });

  it('Given more in envelopes than there is, When the budget opens, Then it says so', async () => {
    // Given
    serve(budget({ unassigned: -500, canAssign: -500 }));

    // When
    open('budget/2026-12');
    const label = await screen.findByText(
      'short: more is owed or assigned than you have',
    );

    // Then
    expect(label.parentElement).toHaveClass('hero', 'short');
  });

  it('Given no envelopes, When the first is created, Then its name is sent', async () => {
    // Given
    const sent = serve(budget({ envelopes: [] }));
    open('budget/2026-12');

    // When
    await fill('Name', 'Groceries');
    await press('Create envelope');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'POST', path: 'envelopes', body: { name: 'Groceries' } },
    ]);
  });

  it('Given no envelopes, When the budget opens, Then it explains what they are', async () => {
    // Given
    serve(budget({ envelopes: [] }));

    // When
    open('budget/2026-12');

    // Then
    expect(await screen.findByText(/^An envelope is/)).toBeInTheDocument();
  });

  it('Given some envelopes, When the budget opens, Then the explanation is gone and the form is folded away', async () => {
    // Given
    serve(budget({}));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect([
      screen.queryByText(/^An envelope is/),
      document.querySelector('details')?.open,
    ]).toEqual([null, false]);
  });
});

describe('one envelope', () => {
  it('Given an envelope, When opened, Then the four numbers show', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e1/2026-12');
    await screen.findByRole('heading', { name: 'Groceries' });

    // Then
    expect(document.querySelector('dl')).toHaveTextContent(
      'From last month$10.00Assigned$50.00Spent$25.50Left$34.50',
    );
  });

  it('Given spending from two envelopes, When one is opened, Then only its own shows', async () => {
    // Given
    serve({
      ...budget({}),
      'GET entries/2026-12': [
        { id: 'x1', kind: 'Spending', description: 'Milk', envelopeId: 'e1' },
        { id: 'x2', kind: 'Spending', description: 'Film', envelopeId: 'e2' },
      ].map((entry) => ({ ...entry, date: '2026-12-05', amount: 100 })),
    });

    // When
    open('envelope/e1/2026-12');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('li summary')].map(
        (row) => row.firstChild?.textContent,
      ),
    ).toEqual(['Milk']);
  });

  it('Given money left on the 24th, When the envelope opens, Then it says how much that is for each of the eight days', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(await screen.findByText(/a day until/)).toHaveTextContent(
      'That leaves $4.31 a day until the end of the month.',
    );
  });

  it('Given savings that nothing was spent from, When they open, Then they aren’t shared out over the days', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, spent: 0 }] }));

    // When
    open('envelope/e1/2026-12');
    await screen.findByText('Take money out');

    // Then
    expect(screen.queryByText(/a day until/)).toBeNull();
  });

  it('Given seven cents left for eight days, When the envelope opens, Then it doesn’t offer nothing a day', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, left: 7 }] }));

    // When
    open('envelope/e1/2026-12');
    await screen.findByText('Take money out');

    // Then
    expect(screen.queryByText(/a day until/)).toBeNull();
  });

  it('Given an overspent envelope, When it opens, Then there is nothing to share out over the days', async () => {
    // Given
    serve(budget({ envelopes: [fun] }));

    // When
    open('envelope/e2/2026-12');
    await screen.findByText('Take money out');

    // Then
    expect(screen.queryByText(/a day until/)).toBeNull();
  });

  it('Given last month, When the envelope opens, Then there are no days left to share out over', async () => {
    // Given
    serve({
      'GET budget/2026-11': { envelopes: [groceries] },
      'GET spending/2026-11/e1': [],
    });

    // When
    open('envelope/e1/2026-11');
    await screen.findByText('Take money out');

    // Then
    expect(screen.queryByText(/a day until/)).toBeNull();
  });

  it('Given an envelope without a goal, When one is set, Then it is sent', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('How much, or 0 for no goal', '600');
    fireEvent.click(await screen.findByText('Save goal'));

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'PUT',
        path: 'envelopes/e1/goal',
        body: { goal: 60000, by: null },
      },
    ]);
  });

  it('Given an envelope, When a goal is set for July, Then that month is sent', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('How much, or 0 for no goal', '3000');
    await fill('When', '2027-07');
    await press('Save goal');

    // Then
    expect((await saved(sent)).map((each) => each.body)).toEqual([
      { goal: 300000, by: '2027-07-01' },
    ]);
  });

  it('Given a goal for a month, When its envelope opens, Then the month shows and is chosen', async () => {
    // Given
    const holiday = { ...groceries, goal: 300000, goalBy: '2027-07-01' };
    serve(budget({ envelopes: [holiday] }));

    // When
    open('envelope/e1/2026-12');
    const goal = await screen.findByText(/^Goal:/);

    // Then
    expect([
      goal.textContent,
      screen.getByLabelText<HTMLSelectElement>('When').value,
    ]).toEqual(['Goal: $3,000.00 by the end of July 2027', '2027-07']);
  });

  it('Given a goal for a month that has passed, When its envelope opens, Then when to have it has to be chosen again', async () => {
    // Given
    const holiday = { ...groceries, goal: 300000, goalBy: '2026-11-01' };
    serve(budget({ envelopes: [holiday] }));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(await screen.findByLabelText('When')).toHaveDisplayValue(
      'Choose when',
    );
  });

  it('Given a goal, When its month can be chosen, Then this month is first and five years are offered', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e1/2026-12');
    const choices = (await screen.findByLabelText('When')).children;

    // Then
    expect([
      choices.length,
      choices[0]?.textContent,
      choices[1]?.textContent,
      choices[60]?.textContent,
    ]).toEqual([
      61,
      'Put it in every month',
      'Have it by the end of December 2026',
      'Have it by the end of November 2031',
    ]);
  });

  it('Given a goal not reached yet, When its envelope opens this month, Then it says what is missing', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, goal: 60000, needs: 25000 }] }));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(await screen.findByText(/more is needed/)).toHaveTextContent(
      '$250.00 more is needed for this envelope’s goal',
    );
  });

  it('Given a goal an old month missed, When its envelope opens for that month, Then nothing is asked for', async () => {
    // Given
    const missed = { envelopes: [{ ...groceries, goal: 60000, needs: 25000 }] };
    serve({
      'GET budget/2026-11': missed,
      'GET spending/2026-11/e1': [],
    });

    // When
    open('envelope/e1/2026-11');
    await screen.findByText(/ready to assign/);

    // Then
    expect(screen.queryByText(/more is needed/)).toBeNull();
  });

  it('Given an envelope without a goal, When it opens, Then the box is empty, ready to type in', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(
      await screen.findByLabelText('How much, or 0 for no goal'),
    ).toHaveValue('');
  });

  it('Given groups, When the budget opens, Then each has its total and the envelopes in none come last', async () => {
    // Given
    serve(
      budget({
        envelopes: [
          { ...fun, name: 'Cinema' },
          { ...groceries, id: 'e4', name: 'Food', group: 'Home' },
          { ...groceries, id: 'e5', name: 'Gifts', group: 'Family' },
          { ...groceries, id: 'e6', name: 'Rent', group: 'Home' },
        ],
      }),
    );

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('h2, .row > span')].map(
        (each) => each.textContent,
      ),
    ).toEqual([
      'Family $34.50',
      'Gifts',
      'Home $69.00',
      'Food',
      'Rent',
      'Other -$30.00',
      'Cinema',
    ]);
  });

  it('Given every envelope in one group, When the budget opens, Then the group still shows', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, group: 'Home' }] }));

    // When
    open('budget/2026-12');

    // Then
    expect(
      await screen.findByRole('heading', { name: 'Home $34.50' }),
    ).toBeVisible();
  });

  it('Given no groups, When the budget opens, Then there are no group headings', async () => {
    // Given
    serve(budget({}));

    // When
    open('budget/2026-12');
    await rows();

    // Then
    expect(screen.queryAllByRole('heading', { level: 2 })).toEqual([]);
  });

  it('Given an envelope, When it is pinned to the top, Then that is sent', async () => {
    // Given
    const sent = serve(budget({ envelopes: [groceries] }));

    // When
    open('envelope/e1/2026-12');
    await press('Pin to the top');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'envelopes/e1/pin', body: { isPinned: true } },
    ]);
  });

  it('Given a pinned envelope, When it is unpinned, Then that is sent', async () => {
    // Given
    const sent = serve(
      budget({ envelopes: [{ ...groceries, isPinned: true }] }),
    );

    // When
    open('envelope/e1/2026-12');
    await press('Unpin from the top');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'envelopes/e1/pin', body: { isPinned: false } },
    ]);
  });

  it('Given an envelope, When a note is written, Then it is sent', async () => {
    // Given
    const sent = serve(budget({ envelopes: [groceries] }));
    open('envelope/e1/2026-12');

    // When
    await fill('Note, such as when it is due', 'Only the market');
    await press('Save note');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'PUT',
        path: 'envelopes/e1/note',
        body: { text: 'Only the market' },
      },
    ]);
  });

  it('Given a note, When it is cleared, Then that is sent', async () => {
    // Given
    const sent = serve(
      budget({ envelopes: [{ ...groceries, note: 'Only the market' }] }),
    );
    open('envelope/e1/2026-12');

    // When
    await fill('Note, such as when it is due', '');
    await press('Save note');

    // Then
    expect((await saved(sent)).map(({ body }) => body)).toEqual([{ text: '' }]);
  });

  it('Given an envelope with a note, When it opens, Then the note shows and can be changed', async () => {
    // Given
    const note = 'Only the market';
    serve(budget({ envelopes: [{ ...groceries, note }] }));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect([
      (await screen.findByText(note)).tagName,
      (await screen.findByDisplayValue(note)).getAttribute('name'),
    ]).toEqual(['P', 'note']);
  });

  it('Given a group, When it is typed for another envelope, Then it is sent', async () => {
    // Given
    const sent = serve(budget({ envelopes: [groceries] }));
    open('envelope/e1/2026-12');

    // When
    await fill('Group, such as Home, or blank for none', 'Home');
    await press('Save group');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'envelopes/e1/group', body: { name: 'Home' } },
    ]);
  });

  it('Given groups, When an envelope opens, Then its own is filled in and the others are suggested once', async () => {
    // Given
    serve(
      budget({
        envelopes: [
          { ...groceries, group: 'Home' },
          { ...fun, group: 'Home' },
          { ...old, group: 'Family' },
          { ...fun, id: 'e4' },
        ],
      }),
    );

    // When
    open('envelope/e1/2026-12');
    const box = await screen.findByLabelText<HTMLInputElement>(
      'Group, such as Home, or blank for none',
    );

    // Then
    expect([
      box.value,
      ...[...(box.list?.options ?? [])].map((option) => option.value),
    ]).toEqual(['Home', 'Home', 'Family']);
  });

  it('Given an envelope with a goal, When it opens, Then the goal shows without unfolding anything', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, goal: 60050 }] }));

    // When
    open('envelope/e1/2026-12');

    // Then
    expect(await screen.findByText(/^Goal:/)).toBeVisible();
  });

  it('Given an envelope with a goal, When it opens, Then the goal shows and can be changed', async () => {
    // Given
    serve(budget({ envelopes: [{ ...groceries, goal: 60050 }] }));

    // When
    open('envelope/e1/2026-12');
    const goal = await screen.findByText(/^Goal:/);

    // Then
    expect([
      goal.textContent,
      screen.getByLabelText<HTMLInputElement>('How much, or 0 for no goal')
        .value,
    ]).toEqual(['Goal: $600.50 every month', '600.50']);
  });

  it('Given unassigned money, When some is put in, Then the amount is sent for that month', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('Amount to put in', '20');
    await press('Assign');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'budget/2026-12/assign',
        body: { envelopeId: 'e1', amount: 2000 },
      },
    ]);
  });

  it('Given money in an envelope, When some is taken out, Then it goes back to unassigned', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('Amount to take out', '5');
    await press('Move');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'budget/2026-12/take-back',
        body: { envelopeId: 'e1', amount: 500 },
      },
    ]);
  });

  it('Given two envelopes, When money is moved between them, Then both are sent', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('Amount to take out', '5');
    await fill('To', 'e2');
    await press('Move');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'budget/2026-12/move',
        body: { fromEnvelopeId: 'e1', toEnvelopeId: 'e2', amount: 500 },
      },
    ]);
  });

  it('Given archived and other envelopes, When choosing where money goes, Then only usable places are offered', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e1/2026-12');
    const places = await screen.findByLabelText('To');

    // Then
    expect(
      [...places.querySelectorAll('option')].map((option) => option.text),
    ).toEqual(['Back to unassigned money', 'Fun']);
  });

  it('Given an overspent envelope, When opened, Then nothing can be moved out', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e2/2026-12');

    // Then
    expect(await screen.findByText('$0.00 can be moved')).toBeInTheDocument();
  });

  it('Given an envelope, When renamed, Then the new name is sent', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await fill('New name', 'Food');
    await press('Rename');

    // Then
    expect(await saved(sent)).toEqual([
      { method: 'PUT', path: 'envelopes/e1/name', body: { name: 'Food' } },
    ]);
  });

  it('Given an envelope, When archived, Then the app goes back to the month', async () => {
    // Given
    const sent = serve(budget({}));
    open('envelope/e1/2026-12');

    // When
    await press('Archive');
    await screen.findByText('ready to assign');

    // Then
    expect([sent, window.location.hash]).toEqual([
      [{ method: 'POST', path: 'envelopes/e1/archive', body: {} }],
      '#/budget/2026-12',
    ]);
  });

  it('Given an archived envelope, When opened, Then it can only be looked at', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/e3/2026-12');
    await screen.findByText('This envelope is archived.');

    // Then
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });

  it('Given an envelope that isn’t in this month, When opened, Then it says so', async () => {
    // Given
    serve(budget({}));

    // When
    open('envelope/none/2026-12');

    // Then
    expect(
      await screen.findByText('This envelope isn’t in use in December 2026.'),
    ).toBeInTheDocument();
  });
});
