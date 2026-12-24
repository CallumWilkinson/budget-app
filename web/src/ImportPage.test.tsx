import { fireEvent, screen } from '@testing-library/react';
import { fill, open, press, refusal, rows, saved, serve } from './test-setup';

const aldi = {
  id: 'r1',
  date: '2026-12-05',
  amount: -1250,
  description: 'Aldi',
  status: 'New',
  envelopeId: 'e1',
  similarOn: null,
  billId: null,
};
const gym = {
  id: 'b1',
  name: 'Gym',
  due: '2026-12-07',
  accountId: 'a1',
  envelopeId: 'e1',
};
const salary = {
  ...gym,
  id: 'b2',
  name: 'Salary',
  due: '2026-12-04',
  envelopeId: null,
};
const card = { ...gym, id: 'b3', name: 'Card fee', accountId: 'a2' };
const save = {
  ...gym,
  id: 'b4',
  name: 'Save',
  envelopeId: null,
  toAccountId: 'a2',
};
const saveHere = {
  ...save,
  id: 'b5',
  name: 'Top up',
  accountId: 'a2',
  toAccountId: 'a1',
};
const withBills = { 'GET bills': [gym, salary, card, save, saveHere] };
const pay = {
  ...aldi,
  id: 'r2',
  amount: 200000,
  description: 'Pay',
  envelopeId: null,
};
const answers = {
  'GET accounts': [
    { id: 'a1', name: 'Everyday', openedOn: '2026-12-01', balance: 0 },
    { id: 'a2', name: 'Savings', openedOn: '2026-12-01', balance: 0 },
  ],
  'GET budget/2026-12': {
    envelopes: [
      { id: 'e1', name: 'Groceries', isArchived: false },
      { id: 'e2', name: 'Old', isArchived: true },
    ],
  },
  'GET entries/2026-12': [],
};

async function chooseFile(text = 'csv') {
  fireEvent.change(await screen.findByLabelText('CSV file'), {
    target: { files: [new File([text], 'bank.csv')] },
  });
  await press('Read the file');
}

async function readFile(...found: object[]) {
  return readFileWith({}, ...found);
}

async function readFileWith(others: object, ...found: object[]) {
  const sent = serve({
    ...answers,
    ...others,
    'POST accounts/a1/import/preview': found,
  });
  open('import/a1');
  await chooseFile();
  await rows();
  sent.length = 0;

  return sent;
}

function choose(description: string, value: string) {
  fireEvent.change(
    screen.getByRole('combobox', { name: new RegExp(description) }),
    {
      target: { value },
    },
  );
}

describe('importing a bank’s file', () => {
  it('Given an account, When it opens, Then it leads to importing into it', async () => {
    // Given
    serve(answers);

    // When
    open('account/a1');

    // Then
    expect(
      await screen.findByRole('link', { name: 'Import from your bank' }),
    ).toHaveAttribute('href', '#/import/a1');
  });

  it('Given a file, When it is read, Then its text is sent to be checked', async () => {
    // Given
    const sent = serve({
      ...answers,
      'POST accounts/a1/import/preview': [],
    });
    open('import/a1');

    // When
    await chooseFile('05/12/2026,-12.50,Aldi');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'accounts/a1/import/preview',
        body: { csv: '05/12/2026,-12.50,Aldi', moneyOutIsPlus: false },
      },
    ]);
  });

  it('Given a card’s file that shows money out without a minus, When it is read that way, Then the server is told', async () => {
    // Given
    const sent = serve({
      ...answers,
      'POST accounts/a1/import/preview': [],
    });
    open('import/a1');

    // When
    await fill('How this file shows money out', 'plus');
    await chooseFile('05/12/2026,12.50,Aldi');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'accounts/a1/import/preview',
        body: { csv: '05/12/2026,12.50,Aldi', moneyOutIsPlus: true },
      },
    ]);
  });

  it('Given no file, When reading is tapped, Then it asks for one', async () => {
    // Given
    serve({});
    open('import/a1');

    // When
    await press('Read the file');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Choose a file first.',
    );
  });

  it('Given a huge file, When it is read, Then it is refused without sending it', async () => {
    // Given
    serve({});
    open('import/a1');

    // When
    await chooseFile('x'.repeat(1_000_001));

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'That file is too big. Download a shorter period from your bank.',
    );
  });

  it('Given a file that isn’t from a bank, When it is read, Then the server’s reason shows', async () => {
    // Given
    serve({ 'POST accounts/a1/import/preview': refusal(422, 'Not a bank.') });
    open('import/a1');

    // When
    await chooseFile();

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent('Not a bank.');
  });

  it('Given lines of each sort, When they are listed, Then the likely choice is already made', async () => {
    // Given
    const cinema = { ...aldi, id: 'r3', envelopeId: null };
    const old = { ...pay, id: 'r4', status: 'BeforeOpening' };
    const twice = { ...aldi, id: 'r5', status: 'AlreadyThere' };
    const matched = { ...aldi, id: 'r6', status: 'BeforeCorrection' };

    // When
    await readFile(aldi, pay, cinema, old, twice, matched);

    // Then
    expect(
      screen
        .getAllByRole<HTMLSelectElement>('combobox')
        .map((each) => [
          each.closest('label')?.querySelector('small')?.textContent,
          each.selectedOptions[0]?.textContent,
        ]),
    ).toEqual([
      ['Sat, 5 Dec', 'Groceries'],
      ['Sat, 5 Dec', 'Income'],
      ['Sat, 5 Dec', 'Choose an envelope'],
      ['Sat, 5 Dec · From before this account was opened', 'Leave out'],
      ['Sat, 5 Dec · Looks like it’s already there', 'Leave out'],
      ['Sat, 5 Dec · May be part of when you matched the bank', 'Leave out'],
    ]);
  });

  it('Given a line like an entry from another day, When it is listed, Then it asks whether they are the same', async () => {
    // Given
    const late = { ...aldi, similarOn: '2026-12-03' };

    // When
    await readFile(late);

    // Then
    expect(
      screen
        .getByRole('combobox', { name: /from Thu, 3 Dec/ })
        .querySelector('option:checked'),
    ).toHaveTextContent('Is it the same one?');
  });

  it('Given a line that is the same as an entry, When it is left out, Then only the other lines are imported', async () => {
    // Given
    const late = { ...aldi, similarOn: '2026-12-03' };
    const sent = await readFile(late, pay);
    choose('Aldi', 'leave-out');

    // When
    await press('Import');

    // Then
    expect((await saved(sent)).map((each) => each.body)).toEqual([
      { rows: [expect.objectContaining({ id: 'r2' })] },
    ]);
  });

  it('Given money in and money out, When choosing, Then each offers only what makes sense', async () => {
    // Given
    await readFile(aldi, pay);

    // When
    const lists = screen.getAllByRole<HTMLSelectElement>('combobox');

    // Then
    expect(
      lists.map((list) => [
        ...[...list.options].map((option) => option.text),
        ...[...list.querySelectorAll('optgroup')].map((group) => group.label),
      ]),
    ).toEqual([
      [
        'Choose an envelope',
        'Leave out',
        'Groceries',
        'Savings',
        'Spent from',
        'Transfer to',
      ],
      [
        'Choose an envelope',
        'Leave out',
        'Income',
        'Groceries',
        'Savings',
        'Refund to',
        'Transfer from',
      ],
    ]);
  });

  it('Given lines with choices made, When imported, Then those kept are sent with where they go', async () => {
    // Given
    const sent = await readFile(
      aldi,
      pay,
      { ...aldi, id: 'r3', description: 'To savings' },
      { ...aldi, id: 'r4', description: 'Not mine' },
    );

    // When
    choose('To savings', 'account a2');
    choose('Not mine', 'leave-out');
    await press('Import');

    // Then
    expect((await saved(sent))[0]).toMatchObject({
      path: 'accounts/a1/import',
      body: {
        rows: [
          { id: 'r1', envelopeId: 'e1', otherAccountId: null },
          { id: 'r2', envelopeId: null, otherAccountId: null },
          { id: 'r3', envelopeId: null, otherAccountId: 'a2' },
        ],
      },
    });
  });

  it('Given bills, When lines are listed, Then each offers those of this account that go the same way', async () => {
    // Given
    await readFileWith(withBills, aldi, pay);

    // When
    const groups = [...document.querySelectorAll('optgroup')];

    // Then
    expect(
      groups
        .filter((group) => group.label.endsWith('regularly'))
        .map((group) => [group.label, group.textContent]),
    ).toEqual([
      ['Goes out regularly', 'Gym (bill)Save (regular transfer)'],
      [
        'Comes in regularly',
        'Salary (regular income)Top up (regular transfer)',
      ],
    ]);
  });

  it('Given a line that is probably for a bill, When imported without changes, Then it pays the bill that was due when the file was read', async () => {
    // Given
    const sent = await readFileWith(
      withBills,
      { ...aldi, billId: 'b1' },
      { ...pay, billId: 'b2' },
      { ...aldi, id: 'r3' },
    );

    // When
    await press('Import');

    // Then
    expect((await saved(sent))[0]?.body).toMatchObject({
      rows: [
        { id: 'r1', envelopeId: null, bill: { id: 'b1', due: '2026-12-07' } },
        { id: 'r2', envelopeId: null, bill: { id: 'b2', due: '2026-12-04' } },
        { id: 'r3', envelopeId: 'e1' },
      ],
    });
  });

  it('Given a bill that was just added, When its line is listed, Then the usual envelope is chosen, not nothing', async () => {
    // Given
    const late = { ...aldi, billId: 'b9' };

    // When
    await readFileWith(withBills, late);

    // Then
    expect(screen.getByRole('combobox')).toHaveDisplayValue('Groceries');
  });

  it('Given an import, When it is saved, Then the activity shows', async () => {
    // Given
    await readFile(aldi);

    // When
    await press('Import');

    // Then
    expect(
      await screen.findByText('Nothing recorded this month.'),
    ).toBeInTheDocument();
  });

  it('Given every line is left out, When imported, Then it says that nothing was saved', async () => {
    // Given
    await readFile({ ...aldi, status: 'AlreadyThere' });

    // When
    await press('Import');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Every line is left out, so nothing was saved.',
    );
  });
});
