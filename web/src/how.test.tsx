import { fireEvent, screen } from '@testing-library/react';
import { open, press, serve } from './test-setup';

/** What the model shows: the three balances, then the message. */
function shown(): (string | null | undefined)[] {
  return [
    ...[...document.querySelectorAll('.pots li')].map((pot) => pot.textContent),
    screen.getByRole('status').textContent,
  ];
}

const history = () =>
  screen
    .getAllByRole('listitem')
    .filter((each) => each.closest('.happened'))
    .map((each) => each.textContent);

describe('how it works', () => {
  beforeEach(async () => {
    serve({});
    open('how');
    await screen.findByText('What the app saves');
  });

  it('Given the model, When it opens, Then the balances come from what happened', () => {
    // Given
    const events = history();

    // When
    const balances = shown();

    // Then
    expect([events, balances]).toEqual([
      ['Pay came in: $200', 'Put $100 in Groceries', 'Spent $30 on groceries'],
      ['$100Unassigned', '$70Groceries', '$0Fun', ''],
    ]);
  });

  it('Given $100 unassigned, When both envelopes get $50, Then nothing is left to share out', async () => {
    // Given
    await press('Put $50 in Groceries');

    // When
    await press('Put $50 in Fun');

    // Then
    expect([...shown(), ...history().slice(3)]).toEqual([
      '$0Unassigned',
      '$120Groceries',
      '$50Fun',
      'Saved: Put $50 in Fun. Every balance was worked out again from the list.',
      'Put $50 in Groceries',
      'Put $50 in Fun',
    ]);
  });

  it('Given nothing unassigned, When more is put in an envelope, Then it is refused and nothing is saved', async () => {
    // Given
    await press('Put $50 in Fun');
    await press('Put $50 in Fun');

    // When
    await press('Put $50 in Fun');

    // Then
    expect([shown().at(-1), history().length]).toEqual([
      'Refused: Put $50 in Fun. You don’t have that much unassigned money, so nothing was saved.',
      5,
    ]);
  });

  it('Given pay and spending, When both are undone, Then they stay on the list but don’t count', async () => {
    // Given
    await press('Get paid $100');
    await press('Spend $30 on groceries');

    // When
    await press('Undo last pay or purchase');
    await press('Undo last pay or purchase');

    // Then
    expect([shown(), history().slice(3)]).toEqual([
      [
        '$100Unassigned',
        '$70Groceries',
        '$0Fun',
        'Undone: Pay came in: $100. It stays on the list, but no longer counts.',
      ],
      [
        'Pay came in: $100',
        'Spent $30 on groceries',
        'Undone: Spent $30 on groceries',
        'Undone: Pay came in: $100',
      ],
    ]);
  });

  it('Given pay and one purchase, When both are undone, Then only what was shared out is left and undo is off', () => {
    // Given
    const undo = screen.getByRole('button', {
      name: 'Undo last pay or purchase',
    });

    // When
    fireEvent.click(undo);
    const isOffAfterOne = undo.matches(':disabled');
    fireEvent.click(undo);

    // Then
    expect([
      ...shown().slice(0, 3),
      isOffAfterOne,
      undo.matches(':disabled'),
    ]).toEqual(['-$100Unassigned', '$100Groceries', '$0Fun', false, true]);
  });

  it('Given three events, When looking back to the second, Then the balances are as they were', () => {
    // Given
    const slider = screen.getByLabelText('Look back');

    // When
    fireEvent.change(slider, { target: { value: '2' } });

    // Then
    expect([shown(), slider.getAttribute('aria-valuetext')]).toEqual([
      [
        '$100Unassigned',
        '$100Groceries',
        '$0Fun',
        'The app shows any past day the same way: it stops there.',
      ],
      'after 2 of 3',
    ]);
  });

  it('Given three events, When looking back to the first, Then the later ones are faded and only pay is in an envelope', () => {
    // Given
    const slider = screen.getByLabelText('Look back');

    // When
    fireEvent.change(slider, { target: { value: '1' } });

    // Then
    expect([
      [...document.querySelectorAll('.happened .muted')].map(
        (each) => each.textContent,
      ),
      [...document.querySelectorAll('.pots li')].map(
        (pot) => pot.querySelectorAll('.note').length,
      ),
    ]).toEqual([
      ['Put $100 in Groceries', 'Spent $30 on groceries'],
      [1, 0, 0],
    ]);
  });

  it('Given the choices, When a visitor wants to know more, Then each leads to its document', () => {
    // Given
    const repository = 'https://github.com/callumwilkinson/budget-app';

    // When
    const links = screen
      .getAllByRole('link')
      .map((link) => link.getAttribute('href'))
      .filter((address) => address?.startsWith(repository))
      .map((address) => address?.replace(repository, ''));

    // Then
    expect(links).toEqual([
      '/blob/main/docs/adr/0002-event-sourcing-with-marten.md',
      '/blob/main/docs/adr/0007-one-ledger-and-the-money-rules.md',
      '/blob/main/docs/adr/0011-a-browser-edition-without-a-server.md',
      '/blob/main/docs/how-it-was-built.md',
      '',
    ]);
  });

  it('Given an earlier moment, When something new happens, Then the model is back at now', async () => {
    // Given
    fireEvent.change(screen.getByLabelText('Look back'), {
      target: { value: '1' },
    });

    // When
    await press('Get paid $100');

    // Then
    expect(shown().slice(0, 3)).toEqual([
      '$200Unassigned',
      '$70Groceries',
      '$0Fun',
    ]);
  });
});

describe('the way to how it works', () => {
  it('Given the accounts, When they open, Then a link leads to how the app works', async () => {
    // Given
    serve({ 'GET accounts': [] });

    // When
    open('accounts');

    // Then
    expect(await screen.findByText('How this app works')).toHaveAttribute(
      'href',
      '#/how',
    );
  });
});
