import { fireEvent, screen } from '@testing-library/react';
import {
  appears,
  fill,
  open,
  press,
  refusal,
  rows,
  saved,
  serve,
} from './test-setup';

describe('bills', () => {
  const internet = {
    id: 'b1',
    name: 'Internet',
    amount: 7950,
    due: '2026-12-31',
    every: 'Monthly',
    leftThisMonth: 7950,
    account: 'Everyday',
    envelope: 'Home',
    accountId: 'a1',
    envelopeId: 'e1',
  };
  const rent = {
    ...internet,
    id: 'b2',
    name: 'Rent',
    amount: 60000,
    due: '2026-12-23',
    every: 'Weekly',
    leftThisMonth: 120000,
  };
  const pay = {
    ...internet,
    id: 'b3',
    name: 'Pay',
    amount: 245000,
    leftThisMonth: 245000,
    envelope: null,
    envelopeId: null,
  };
  const save = {
    ...pay,
    id: 'b4',
    name: 'Save',
    amount: 20000,
    toAccount: 'Savings',
    toAccountId: 'a2',
  };
  const accounts = [
    { id: 'a1', name: 'Everyday', openedOn: '2026-01-01', balance: 0 },
  ];
  const savings = { ...accounts[0], id: 'a2', name: 'Savings' };
  const budget = {
    unassigned: 0,
    canAssign: 0,
    sameAsLastMonth: 0,
    neededForGoals: 0,
    envelopes: [
      { id: 'e1', name: 'Home', isArchived: false },
      { id: 'e2', name: 'Old', isArchived: true },
    ],
  };
  const answers = {
    'GET accounts': accounts,
    'GET budget/2026-12': { ...budget, envelopes: [] },
    'GET budget/2026-11': { ...budget, envelopes: [] },
  };

  /** An account whose changes and balances after them come in pairs. */
  function ahead(balance: number, pairs: number[]) {
    const comingUp = pairs.flatMap((change, index) =>
      index % 2 === 0
        ? [
            {
              date: `2027-01-0${String(5 + index / 2)}`,
              name: `Due ${String(index / 2)}`,
              change,
              balance: pairs[index + 1],
            },
          ]
        : [],
    );

    return { id: 'a1', name: 'Everyday', balance, comingUp };
  }

  it('Given a bill, When the bills open, Then a link leads to the calendar file', async () => {
    // Given
    serve({ ...answers, 'GET bills': [rent] });

    // When
    open('bills');

    // Then
    expect(
      await screen.findByText('Add these to your phone’s calendar'),
    ).toHaveAttribute('href', '/api/bills/calendar.ics');
  });

  it('Given a late bill and a later one, When bills are opened, Then each says when it is due', async () => {
    // Given
    serve({
      ...answers,
      'GET bills': [rent, { ...internet, due: '2026-12-24' }],
    });

    // When
    open('bills');

    // Then
    expect(await rows()).toEqual([
      'Rent$600.00Every weekWas due Wed, 23 Dec',
      'Internet$79.50Every monthDue Thu, 24 Dec',
    ]);
  });

  it('Given bills due this month, When bills are opened, Then it says what is still to pay', async () => {
    // Given
    serve({ ...answers, 'GET bills': [rent, internet] });

    // When
    open('bills');

    // Then
    expect(await screen.findByText(/Still to pay/)).toHaveTextContent(
      'Still to pay by Thu, 31 Dec: $1,279.50',
    );
  });

  it('Given only bills due later, When bills are opened, Then nothing is still to pay', async () => {
    // Given
    serve({ ...answers, 'GET bills': [{ ...internet, leftThisMonth: 0 }] });

    // When
    open('bills');
    await rows();

    // Then
    expect(screen.queryByText(/Still to pay/)).not.toBeInTheDocument();
  });

  it('Given a late bill, When bills are opened, Then only that one stands out', async () => {
    // Given
    serve({
      ...answers,
      'GET bills': [rent, { ...internet, due: '2026-12-24' }],
    });

    // When
    open('bills');
    await rows();

    // Then
    expect(
      [...document.querySelectorAll('.row')].map((row) => row.className),
    ).toEqual(['row short', 'row']);
  });

  it('Given bills that come at different times, When bills are opened, Then it says what they cost in a month and a year', async () => {
    // Given
    const one = { ...internet, amount: 100 };
    serve({
      ...answers,
      'GET bills': [
        { ...one, id: 'w', every: 'Weekly' },
        { ...one, id: 'f', every: 'Fortnightly' },
        { ...one, id: 'm', every: 'Monthly' },
        { ...one, id: 'q', every: 'Quarterly' },
        { ...one, id: 'y', every: 'Yearly' },
      ],
    });

    // When
    open('bills');

    // Then
    expect(await screen.findByText(/^Your bills come/)).toHaveTextContent(
      /^Your bills come to about \$7\.92 a month, or \$95\.00 a year\.$/,
    );
  });

  it('Given bills and regular income, When bills are opened, Then it says how much of the income they take', async () => {
    // Given
    serve({
      ...answers,
      'GET bills': [
        { ...internet, amount: 10000 },
        { ...pay, amount: 13900, every: 'Fortnightly' },
      ],
    });

    // When
    open('bills');

    // Then
    expect(await screen.findByText(/^Your bills come/)).toHaveTextContent(
      'or $1,200.00 a year. That is 33% of your regular income.',
    );
  });

  it('Given only regular income, When bills are opened, Then no cost shows', async () => {
    // Given
    serve({ ...answers, 'GET bills': [pay] });

    // When
    open('bills');
    await screen.findByRole('link', { name: /^Pay/ });

    // Then
    expect(screen.queryByText(/^Your bills come/)).toBeNull();
  });

  it('Given no bills, When bills are opened, Then it says what they are for', async () => {
    // Given
    serve(answers);

    // When
    open('bills');

    // Then
    expect(
      await screen.findByText(/^Add what you pay regularly/),
    ).toBeVisible();
  });

  it('Given an account and an envelope, When a bill is added, Then it is sent', async () => {
    // Given
    const sent = serve({ ...answers, 'GET budget/2026-12': budget });
    open('bills');

    // When
    await fill('Name', 'Phone');
    await fill('Amount, or your best guess', '45');
    await fill('Paid from envelope', 'e1');
    await fill('Paid from account', 'a1');
    await fill('Next due', '2027-01-05');
    await press('Add');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills',
        body: {
          name: 'Phone',
          amount: 4500,
          envelopeId: 'e1',
          toAccountId: null,
          accountId: 'a1',
          every: 'Monthly',
          firstDue: '2027-01-05',
        },
      },
    ]);
  });

  it('Given payments that look regular, When bills are opened, Then each says how much and how often', async () => {
    // Given
    serve({ ...answers, 'GET bills/regular': [pay, internet] });

    // When
    open('bills');

    // Then
    expect(
      (await screen.findAllByText(/, every month$/)).map(
        (each) => each.textContent,
      ),
    ).toEqual(['Pay, $2,450.00, every month', 'Internet, $79.50, every month']);
  });

  it('Given a payment that looks regular, When it is added, Then what was paid is sent as a bill', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET budget/2026-12': budget,
      'GET bills': [rent],
      'GET bills/regular': [internet],
    });
    open('bills');

    // When
    await press('Add this bill');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills',
        body: {
          name: 'Internet',
          amount: 7950,
          envelopeId: 'e1',
          toAccountId: null,
          accountId: 'a1',
          every: 'Monthly',
          firstDue: '2026-12-31',
        },
      },
    ]);
  });

  it('Given pay and a bill that look regular, When bills are opened, Then each form knows which it is', async () => {
    // Given
    serve({ ...answers, 'GET bills/regular': [pay, internet] });

    // When
    open('bills');
    await screen.findByRole('button', {
      name: 'Add this income',
      hidden: true,
    });

    // Then
    expect(
      screen
        .getAllByRole<HTMLInputElement>('radio', { hidden: true })
        .map((radio) => radio.checked),
    ).toEqual([
      ...[true, false, false],
      ...[false, true, false],
      ...[true, false, false],
    ]);
  });

  it('Given nothing regular, When bills are opened, Then nothing is offered', async () => {
    // Given
    serve({ ...answers, 'GET bills': [rent] });

    // When
    open('bills');
    await screen.findByRole('link', { name: /^Rent/ });

    // Then
    expect(screen.queryByText('These look regular')).toBeNull();
  });

  it('Given an account, When regular pay is added, Then it is sent without an envelope', async () => {
    // Given
    const sent = serve(answers);
    open('bills');

    // When
    fireEvent.click(await screen.findByLabelText('Income'));
    await fill('Name', 'Pay');
    await fill('Amount, or your best guess', '2450');
    await fill('Paid into account', 'a1');
    await fill('How often', 'Fortnightly');
    await fill('Next due', '2027-01-05');
    await press('Add');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills',
        body: {
          name: 'Pay',
          amount: 245000,
          envelopeId: null,
          toAccountId: null,
          accountId: 'a1',
          every: 'Fortnightly',
          firstDue: '2027-01-05',
        },
      },
    ]);
  });

  it('Given two accounts, When a regular transfer is added, Then it is sent with both and no envelope', async () => {
    // Given
    const sent = serve({ ...answers, 'GET accounts': [...accounts, savings] });
    open('bills');

    // When
    fireEvent.click(await screen.findByLabelText('A transfer'));
    await fill('Name', 'Save');
    await fill('Amount, or your best guess', '200');
    await fill('From account', 'a1');
    await fill('To account', 'a2');
    await fill('Next due', '2027-01-05');
    await press('Add');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills',
        body: {
          name: 'Save',
          amount: 20000,
          envelopeId: null,
          toAccountId: 'a2',
          accountId: 'a1',
          every: 'Monthly',
          firstDue: '2027-01-05',
        },
      },
    ]);
  });

  it('Given a regular transfer, When only its amount is changed, Then it stays a transfer', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [save],
    });
    open('bill/b4/2026-12-31');

    // When
    await fill('Amount, or your best guess', '250');
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      amount: 25000,
      envelopeId: null,
      accountId: 'a1',
      toAccountId: 'a2',
    });
  });

  it('Given regular income, When it is changed to a transfer, Then the money still arrives in the same account', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [pay],
    });
    open('bill/b3/2026-12-31');

    // When
    fireEvent.click(await screen.findByLabelText('A transfer'));
    await fill('From account', 'a2');
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      accountId: 'a2',
      toAccountId: 'a1',
    });
  });

  it('Given regular income, When it becomes a transfer, Then only where it comes from is still to choose', async () => {
    // Given
    serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [pay],
    });
    open('bill/b3/2026-12-31');

    // When
    fireEvent.click(await screen.findByLabelText('A transfer'));

    // Then
    expect(
      ['From account', 'To account'].map(
        (label) => screen.getByLabelText<HTMLSelectElement>(label).value,
      ),
    ).toEqual(['', 'a1']);
  });

  it('Given a regular transfer, When it is changed to income, Then the money still arrives in the same account', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [save],
    });
    open('bill/b4/2026-12-31');

    // When
    fireEvent.click(await screen.findByLabelText('Income'));
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      accountId: 'a2',
      toAccountId: null,
    });
  });

  it('Given regular income, When its account changes before it becomes a transfer, Then the new account is where it goes', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [pay],
    });
    open('bill/b3/2026-12-31');

    // When
    await fill('Paid into account', 'a2');
    fireEvent.click(screen.getByLabelText('A transfer'));
    await fill('From account', 'a1');
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      accountId: 'a1',
      toAccountId: 'a2',
    });
  });

  it('Given a regular transfer, When its kind is changed and changed back, Then the account that was picked is kept', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET accounts': [...accounts, savings],
      'GET bills': [save],
    });
    open('bill/b4/2026-12-31');

    // When
    await fill('From account', 'a2');
    fireEvent.click(screen.getByLabelText('Income'));
    fireEvent.click(screen.getByLabelText('A transfer'));
    await fill('To account', 'a1');
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      accountId: 'a2',
      toAccountId: 'a1',
    });
  });

  it('Given somebody picked accounts, When what they add is saved, Then the next form starts without them', async () => {
    // Given
    serve({ ...answers, 'GET accounts': [...accounts, savings] });
    open('bills');
    fireEvent.click(await screen.findByLabelText('A transfer'));
    await fill('Name', 'Save');
    await fill('Amount, or your best guess', '30');
    await fill('From account', 'a1');
    await fill('To account', 'a2');
    await fill('Next due', '2027-01-05');

    // When
    await press('Add');

    // Then
    expect(
      (await screen.findByLabelText<HTMLSelectElement>('Paid from account'))
        .value,
    ).toBe('');
  });

  it('Given a regular transfer, When it is opened, Then its page says where the money goes and what to tap', async () => {
    // Given
    serve({ ...answers, 'GET bills': [save] });

    // When
    open('bill/b4/2026-12-31');
    const button = await screen.findByRole('button', { name: 'I moved it' });

    // Then
    expect([
      document.querySelector('.muted')?.textContent,
      ...[...(button.closest('form')?.querySelectorAll('label') ?? [])].map(
        (label) => label.textContent,
      ),
    ]).toEqual([
      'Every month, from the Everyday account to the Savings account',
      'Amount moved',
      'Date moved',
    ]);
  });

  it('Given a bill, pay and a regular transfer, When they are listed, Then only what is spent or earned counts', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet, pay, save] });

    // When
    open('bills');
    await screen.findByText('Every month, to Savings');

    // Then
    expect(
      [...document.querySelectorAll('main > p')].map(
        (each) => each.textContent,
      ),
    ).toEqual([
      'Still to pay by Thu, 31 Dec: $79.50',
      'Still to come in by Thu, 31 Dec: $2,450.00',
      'Your bills come to about $79.50 a month, or $954.00 a year. That is 3% of your regular income.',
    ]);
  });

  it('Given a bill and regular pay, When they are opened, Then what is still to pay and still to come in are apart', async () => {
    // Given
    serve({ ...answers, 'GET bills': [rent, pay] });

    // When
    open('bills');
    await rows();

    // Then
    expect(
      screen.getAllByText(/^Still to/).map((line) => line.textContent),
    ).toEqual([
      'Still to pay by Thu, 31 Dec: $1,200.00',
      'Still to come in by Thu, 31 Dec: $2,450.00',
    ]);
  });

  it('Given regular pay, When it is listed, Then it says that it comes in', async () => {
    // Given
    serve({ ...answers, 'GET bills': [pay] });

    // When
    open('bills');

    // Then
    expect(await rows()).toEqual([
      'Pay$2,450.00Every month, comes inDue Thu, 31 Dec',
    ]);
  });

  it('Given regular pay, When it opens, Then it says where it goes', async () => {
    // Given
    serve({ ...answers, 'GET bills': [pay] });

    // When
    open('bill/b3/2026-12-31');

    // Then
    expect(
      await screen.findByText('Every month, into the Everyday account'),
    ).toBeVisible();
  });

  it('Given regular pay, When only its name is changed, Then it is still money that comes in', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [pay] });
    open('bill/b3/2026-12-31');

    // When
    await fill('Name', 'Salary');
    await press('Save');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      name: 'Salary',
      envelopeId: null,
    });
  });

  it('Given regular pay, When it opens, Then its kind and amount are filled in', async () => {
    // Given
    serve({ ...answers, 'GET bills': [pay] });

    // When
    open('bill/b3/2026-12-31');
    const isPay = await screen.findByLabelText('Income');

    // Then
    expect([
      isPay,
      screen.getByLabelText('A bill'),
      screen.getByLabelText('Amount, or your best guess'),
    ]).toMatchObject([
      { checked: true },
      { checked: false },
      { value: '2450.00' },
    ]);
  });

  it('Given regular pay, When it came in, Then the amount and the day are sent', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [pay] });
    open('bill/b3/2026-12-31');

    // When
    await fill('Amount that came in', '2500');
    await fill('Date it came in', '2026-12-23');
    await press('It came in');

    // Then
    expect((await saved(sent))[0]?.body).toEqual({
      due: '2026-12-31',
      amount: 250000,
      paidOn: '2026-12-23',
    });
  });

  it('Given an archived envelope, When a bill is added, Then it can’t be chosen', async () => {
    // Given
    serve({ ...answers, 'GET budget/2026-12': budget });

    // When
    open('bills');

    // Then
    expect(
      await screen.findByLabelText('Paid from envelope'),
    ).toHaveTextContent(/^Choose an envelopeHome$/);
  });

  it('Given a late bill, When it is paid without changes, Then it is recorded on the day it was due', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [internet, rent] });
    open('bill/b2/2026-12-23');

    // When
    await press('I paid it');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills/b2/pay',
        body: { due: '2026-12-23', amount: 60000, paidOn: '2026-12-23' },
      },
    ]);
  });

  it('Given a bill due later, When it is paid early, Then it is recorded today', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');

    // When
    await fill('Amount paid', '80.10');
    await press('I paid it');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bills/b1/pay',
        body: { due: '2026-12-31', amount: 8010, paidOn: '2026-12-24' },
      },
    ]);
  });

  it('Given a bill, When it is paid, Then the list of bills shows again', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');

    // When
    await press('I paid it');

    // Then
    expect(
      await screen.findByRole('heading', { name: 'Bills and pay' }),
    ).toBeVisible();
  });

  it('Given a bill, When it is skipped, Then only its date is sent', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');

    // When
    await press('Skip this one');
    await screen.findByRole('heading', { name: 'Bills and pay' });

    // Then
    expect(sent).toEqual([
      {
        method: 'POST',
        path: 'bills/b1/skip',
        body: { due: '2026-12-31' },
      },
    ]);
  });

  it('Given a bill, When it is stopped, Then the list of bills shows again', async () => {
    // Given
    const sent = serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');

    // When
    await press('Stop it');
    await screen.findByRole('heading', { name: 'Bills and pay' });

    // Then
    expect(sent).toEqual([{ method: 'POST', path: 'bills/b1/stop', body: {} }]);
  });

  it('Given a bill, When only its amount is changed, Then the rest is sent as it was', async () => {
    // Given
    const sent = serve({
      ...answers,
      'GET budget/2026-12': budget,
      'GET bills': [internet],
    });
    open('bill/b1/2026-12-31');

    // When
    await fill('Amount, or your best guess', '85');
    await press('Save');
    await screen.findByRole('heading', { name: 'Bills and pay' });

    // Then
    expect(sent).toEqual([
      {
        method: 'PUT',
        path: 'bills/b1',
        body: {
          due: '2026-12-31',
          name: 'Internet',
          amount: 8500,
          envelopeId: 'e1',
          toAccountId: null,
          accountId: 'a1',
          every: 'Monthly',
          firstDue: '2026-12-31',
        },
      },
    ]);
  });

  it('Given a bill, When it opens, Then it says how it is paid', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });

    // When
    open('bill/b1/2026-12-31');

    // Then
    expect(
      await screen.findByText(
        'Every month, from the Home envelope and the Everyday account',
      ),
    ).toBeVisible();
  });

  it('Given a bill that somebody else just paid, When it is paid again, Then the page says so instead of offering the next one', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');
    await screen.findByText('I paid it');
    serve({
      ...answers,
      'POST bills/b1/pay': refusal(422, 'That one was already paid.'),
      'GET bills': [{ ...internet, due: '2027-01-31' }],
    });

    // When
    await press('I paid it');

    // Then
    expect(await screen.findByText(/^This one was already paid/)).toBeVisible();
  });

  it('Given a bill that somebody else changes, When the page shows it, Then the forms have the new values', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });
    open('bill/b1/2026-12-31');
    await screen.findByDisplayValue('Internet');
    serve({
      ...answers,
      'GET bills': [{ ...internet, name: 'Fibre', amount: 9000 }],
    });

    // When
    window.dispatchEvent(new Event('visibilitychange'));
    await screen.findByRole('heading', { name: 'Fibre' });

    // Then
    expect(
      ['Name', 'Amount paid'].map(
        (label) => screen.getByLabelText<HTMLInputElement>(label).value,
      ),
    ).toEqual(['Fibre', '90.00']);
  });

  it('Given bills and pay, When looking ahead, Then the lowest balance stands out and each says what it leaves', async () => {
    // Given
    serve({
      'GET bills/ahead': [ahead(100, [-150, -50, -350, -400, 200, -200])],
    });

    // When
    open('ahead');
    await rows();

    // Then
    expect(document.querySelector('section')).toHaveTextContent(
      'Everyday $1.00The lowest it gets is -$4.00, on Wed, 6 Jan 2027.Due 0-$1.50Tue, 5 Jan 2027leaves -$0.50Due 1-$3.50Wed, 6 Jan 2027leaves -$4.00Due 2$2.00Thu, 7 Jan 2027leaves -$2.00',
    );
  });

  it('Given an account that runs out, When looking ahead, Then only what leaves it below zero stands out', async () => {
    // Given
    serve({ 'GET bills/ahead': [ahead(100, [-100, 0, -50, -50])] });

    // When
    open('ahead');
    await rows();

    // Then
    expect(
      screen
        .getAllByRole('listitem')
        .map((row) => row.classList.contains('short')),
    ).toEqual([false, true]);
  });

  it('Given only pay, When looking ahead, Then it never gets lower', async () => {
    // Given
    serve({ 'GET bills/ahead': [ahead(100, [200, 300])] });

    // When
    open('ahead');

    // Then
    expect(
      await screen.findByText('It never gets lower than it is now.'),
    ).toBeVisible();
  });

  it('Given nothing due, When looking ahead, Then it says so', async () => {
    // Given
    serve({ 'GET bills/ahead': [] });

    // When
    open('ahead');

    // Then
    expect(await screen.findByText('No bills or pay are due.')).toBeVisible();
  });

  it('Given a stopped bill, When its address is opened, Then it says so', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });

    // When
    open('bill/b9/2026-12-31');

    // Then
    expect(await screen.findByText(/^This one was already paid/)).toBeVisible();
  });

  it('Given bills in the next week, When the budget opens, Then it names them', async () => {
    // Given
    serve({
      ...answers,
      'GET bills': [
        rent,
        internet,
        { ...internet, id: 'b3', name: 'Water', due: '2027-01-01' },
      ],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(
      await screen.findByRole('link', {
        name: 'Due by Thu, 31 Dec: Rent, Internet',
      }),
    ).toHaveAttribute('href', '#/bills');
  });

  const insurance = { ...internet, amount: 40000, due: '2027-04-10' };

  /** What a yearly bill in April 2027 needs, when the envelope that pays it is like this. */
  function toSaveFor(bill: object, envelope: object) {
    const home = {
      id: 'e1',
      name: 'Home',
      isArchived: false,
      carriedOver: 0,
      assigned: 0,
    };

    return {
      ...answers,
      'GET bills': [bill],
      'GET budget/2026-12': {
        ...budget,
        envelopes: [{ ...home, goal: 0, goalBy: null, ...envelope }],
      },
    };
  }

  it('Given a bill in April, When it opens in December, Then it says what to put in for five months', async () => {
    // Given
    serve(toSaveFor(insurance, { carriedOver: 9999 }));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await screen.findByText(/has it ready/)).toHaveTextContent(
      'With $60.01 a month, Home has it ready in April 2027.',
    );
  });

  it('Given a bill in April, When saving up for it, Then that becomes the goal of its envelope', async () => {
    // Given
    const sent = serve(
      toSaveFor(insurance, { goal: 5000, goalBy: '2026-12-01' }),
    );
    open('bill/b1/2027-04-10');

    // When
    await press('Make that Home’s goal');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'PUT',
        path: 'envelopes/e1/goal',
        body: { goal: 40000, by: '2027-04-01' },
      },
    ]);
  });

  it('Given an envelope that has the money already, When its bill opens, Then there is nothing to save up', async () => {
    // Given
    serve(toSaveFor(insurance, { carriedOver: 30000, assigned: 10000 }));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  it('Given a goal for a later month, When a bill of its envelope opens, Then the goal is left alone', async () => {
    // Given
    serve(toSaveFor(insurance, { goal: 5000, goalBy: '2027-01-01' }));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  it('Given a goal for every month, When a bill of its envelope opens, Then the goal is left alone', async () => {
    // Given
    serve(toSaveFor(insurance, { goal: 5000 }));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  it('Given a bill of an archived envelope, When it opens, Then there is nothing to save up', async () => {
    // Given
    serve(toSaveFor(insurance, { isArchived: true }));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  it('Given income in April, When it opens, Then there is nothing to save up', async () => {
    // Given
    serve(toSaveFor({ ...insurance, envelopeId: null }, {}));

    // When
    open('bill/b1/2027-04-10');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  it('Given a bill due this month, When it opens, Then there is no time to save up', async () => {
    // Given
    serve(toSaveFor(internet, {}));

    // When
    open('bill/b1/2026-12-31');

    // Then
    expect(await appears('Save up for it')).toBe(false);
  });

  function withLeft(home: number, fun: number) {
    const envelope = { carriedOver: 0, assigned: 0, spent: 0, needs: 0 };

    return {
      ...budget,
      envelopes: [
        { ...envelope, id: 'e1', name: 'Home', group: '', left: home },
        { ...envelope, id: 'e2', name: 'Fun', group: '', left: fun },
      ],
    };
  }

  it('Given an envelope with less than its bills still cost, When the budget opens, Then it says how much more it needs', async () => {
    // Given
    serve({
      ...answers,
      'GET budget/2026-12': withLeft(100000, 0),
      'GET bills': [rent, internet],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(await screen.findByText(/ more for /)).toHaveTextContent(
      'Home needs $279.50 more for this month’s bills',
    );
  });

  it('Given an envelope with just enough for its bills, When the budget opens, Then nothing more is needed', async () => {
    // Given
    serve({
      ...answers,
      'GET budget/2026-12': withLeft(127950, -500),
      'GET bills': [rent, internet],
    });

    // When
    open('budget/2026-12');
    await screen.findByText(/^Due by/);

    // Then
    expect(screen.queryByText(/ more for /)).toBeNull();
  });

  it('Given an archived envelope that still has a bill, When the budget opens, Then it asks for no money, because it can’t get any', async () => {
    // Given
    const { envelopes } = withLeft(0, 0);
    serve({
      ...answers,
      'GET budget/2026-12': {
        ...budget,
        envelopes: envelopes.map((each) => ({ ...each, isArchived: true })),
      },
      'GET bills': [internet],
    });

    // When
    open('budget/2026-12');
    await screen.findByText(/^Due by/);

    // Then
    expect(screen.queryByText(/ more for /)).toBeNull();
  });

  it('Given an overspent envelope, When it has a bill, Then what it needs makes up for both', async () => {
    // Given
    serve({
      ...answers,
      'GET budget/2026-12': withLeft(-1000, 0),
      'GET bills': [internet],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(await screen.findByText(/ more for /)).toHaveTextContent('$89.50');
  });

  it('Given an envelope that needs more for its bills, When that is tapped, Then it leads to the envelope this month', async () => {
    // Given
    serve({
      ...answers,
      'GET budget/2026-12': withLeft(0, 0),
      'GET bills': [internet],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(await screen.findByText(/ more for /)).toHaveAttribute(
      'href',
      '#/envelope/e1/2026-12',
    );
  });

  it('Given an account that bills take below zero, When the budget opens, Then it says when it first runs out', async () => {
    // Given
    serve({
      ...answers,
      'GET bills/ahead': [
        ahead(10000, [-10000, 0, -5000, -5000, -1000, -6000]),
      ],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(await screen.findByRole('link', { name: / short on / })).toEqual(
      expect.objectContaining({
        hash: '#/ahead',
        textContent:
          'Everyday will be $50.00 short on Wed, 6 Jan 2027, after Due 1',
      }),
    );
  });

  it('Given a card and an account that lasts, When the budget opens, Then only the account that runs out is named', async () => {
    // Given
    const card = { ...ahead(-5000, [-1000, -6000]), id: 'a2', name: 'Card' };
    const savings = { ...ahead(0, [-1, -1]), id: 'a3', name: 'Savings' };
    serve({
      ...answers,
      'GET bills/ahead': [ahead(10000, [-10000, 0]), card, savings],
    });

    // When
    open('budget/2026-12');

    // Then
    expect(
      (await screen.findAllByText(/ short on /)).map(
        (each) => each.textContent,
      ),
    ).toEqual(['Savings will be $0.01 short on Tue, 5 Jan 2027, after Due 0']);
  });

  it('Given only later bills, When the budget opens, Then nothing is said about them', async () => {
    // Given
    serve({
      ...answers,
      'GET budget/2026-12': withLeft(0, 0),
      'GET bills': [{ ...internet, due: '2027-01-01' }],
    });

    // When
    open('budget/2026-12');
    await screen.findByText(/ more for /);

    // Then
    expect(screen.queryByText(/^Due by/)).toBeNull();
  });

  it('Given a bill in the next week, When another month opens, Then nothing is said about it', async () => {
    // Given
    serve({ ...answers, 'GET bills': [internet] });

    // When
    open('budget/2026-11');

    // Then
    expect(await appears(/^Due by/)).toBe(false);
  });
});
