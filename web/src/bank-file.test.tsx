import { fireEvent, screen } from '@testing-library/react';
import {
  appears,
  fill,
  open,
  press,
  refusal,
  saved,
  serve,
} from './test-setup';

const everyday = { id: 'a1', name: 'Everyday' };
const savings = { id: 'a2', name: 'Savings' };
const sortedFile = {
  added: 2,
  alreadyThere: 0,
  tooEarly: 0,
  lastDay: '2026-11-05',
};

function answers(accounts: object[], isExample = false) {
  return {
    'GET budget/2026-12': { isExample },
    'GET accounts': accounts,
    'GET spending/2026-11': { months: [], envelopes: [] },
    'POST bank-file': sortedFile,
  };
}

async function dropIn(text: string): Promise<void> {
  fireEvent.change(await screen.findByLabelText('CSV file'), {
    target: { files: [new File([text], 'bank.csv')] },
  });
  await press('Show where my money went');
}

describe('adding a bank file', () => {
  it('Given nothing set up, When a file is dropped in, Then only the file is sent', async () => {
    // Given
    const sent = serve(answers([]));

    // When
    open('bank-file');
    await dropIn('05/11/2026,-5,ALDI');

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'POST',
        path: 'bank-file',
        body: {
          csv: '05/11/2026,-5,ALDI',
          accountId: null,
        },
      },
    ]);
  });

  it('Given two accounts and a card’s file, When it is dropped in, Then the account and how it shows money are sent', async () => {
    // Given
    const sent = serve(answers([everyday, savings]));

    // When
    open('bank-file');
    await fill('Which account it is for', 'a2');
    await fill('How this file shows money out', 'plus');
    await dropIn('05/11/2026,5,ALDI');

    // Then
    expect((await saved(sent))[0]?.body).toEqual({
      csv: '05/11/2026,5,ALDI',
      moneyOutIsPlus: true,
      accountId: 'a2',
    });
  });

  for (const { accounts, holds, isExample } of [
    { holds: 'one account', isExample: false, accounts: [everyday] },
    { holds: 'example money', isExample: true, accounts: [everyday, savings] },
  ]) {
    it(`Given ${holds}, When a file is added, Then it doesn’t ask which account`, async () => {
      // Given
      serve(answers(accounts, isExample));

      // When
      open('bank-file');
      await screen.findByLabelText('CSV file');

      // Then
      expect(screen.queryByText('Which account it is for')).toBeNull();
    });
  }

  for (const { holds, isExample } of [
    { holds: 'example money', isExample: true },
    { holds: 'your own money', isExample: false },
  ]) {
    it(`Given ${holds}, When a file is added, Then it says whether that replaces it: ${String(isExample)}`, async () => {
      // Given
      serve(answers([everyday], isExample));

      // When
      open('bank-file');

      // Then
      expect(await appears(/takes the place of the example money/)).toBe(
        isExample,
      );
    });
  }

  it('Given the server’s edition, When a file is added, Then it doesn’t say that it stays on this computer', async () => {
    // Given
    serve(answers([]));

    // When
    open('bank-file');
    await screen.findByLabelText('CSV file');

    // Then
    expect(screen.queryByText(/stays on this computer/)).toBeNull();
  });

  it('Given one account, When a file is added, Then the page says that it goes there', async () => {
    // Given
    serve(answers([everyday]));

    // When
    open('bank-file');

    // Then
    expect(
      await screen.findByText(/This goes into Everyday\./),
    ).toBeInTheDocument();
  });

  it('Given a file that was dropped in, When the button is pressed again, Then it asks for a file', async () => {
    // Given
    serve({ ...answers([]), 'POST bank-file': { ...sortedFile, added: 0 } });

    // When
    open('bank-file');
    await dropIn('csv');
    await screen.findByRole('status');
    await press('Show where my money went');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Choose a file first.',
    );
  });

  it('Given a file that was dropped in, When the next try fails, Then the old result is gone', async () => {
    // Given
    serve({ ...answers([]), 'POST bank-file': { ...sortedFile, added: 0 } });

    // When
    open('bank-file');
    await dropIn('csv');
    await screen.findByRole('status');
    await press('Show where my money went');
    await screen.findByRole('alert');

    // Then
    expect(screen.queryByText('Nothing was added.')).toBeNull();
  });

  it('Given no file, When it is sent, Then it asks for one', async () => {
    // Given
    serve(answers([]));

    // When
    open('bank-file');
    await press('Show where my money went');

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Choose a file first.',
    );
  });

  it('Given a file with new lines, When it is dropped in, Then where the money went in its last month shows', async () => {
    // Given
    serve(answers([]));

    // When
    open('bank-file');
    await dropIn('csv');

    // Then
    expect(
      await screen.findByRole('heading', { name: 'November 2026' }),
    ).toBeVisible();
  });

  for (const { file, says } of [
    {
      file: { added: 0, alreadyThere: 1 },
      says: 'Nothing was added. 1 line already there.',
    },
    {
      file: { added: 0, alreadyThere: 0 },
      says: 'Nothing was added.',
    },
    {
      file: { added: 1, tooEarly: 2 },
      says: 'Added 1 line. 2 lines left out, from before an account was opened or matched with the bank.',
    },
  ]) {
    it(`Given a file that wasn’t all new, When it is dropped in, Then the page says "${says}"`, async () => {
      // Given
      serve({ ...answers([]), 'POST bank-file': { ...sortedFile, ...file } });

      // When
      open('bank-file');
      await dropIn('csv');

      // Then
      expect((await screen.findByRole('status')).textContent).toBe(says);
    });
  }

  it('Given a file that wasn’t all new, When it is dropped in, Then a link leads to its last month', async () => {
    // Given
    serve({ ...answers([]), 'POST bank-file': { ...sortedFile, added: 0 } });

    // When
    open('bank-file');
    await dropIn('csv');

    // Then
    expect(
      await screen.findByRole('link', { name: 'See where the money went' }),
    ).toHaveAttribute('href', '#/spending/2026-11');
  });
});

describe('sorting shops', () => {
  const shops = {
    'GET shops': {
      shops: [
        { name: 'ZYXW', category: 'Not sorted yet', visits: 1, spent: 500 },
        { name: 'ALDI', category: 'Groceries', visits: 2, spent: 7100 },
      ],
      categories: ['Groceries', 'Health'],
    },
  };

  it('Given two shops, When they are listed, Then each has its total, its visits and its category', async () => {
    // Given
    serve(shops);

    // When
    open('shops');
    const lists = await screen.findAllByRole('combobox');

    // Then
    expect(
      lists.map((list) => [
        list.closest('label')?.querySelector('span')?.textContent,
        list.closest('label')?.querySelector('strong')?.textContent,
        list.closest('label')?.querySelector('small')?.textContent,
        (list as HTMLSelectElement).value,
        [...list.querySelectorAll('option')].map((each) => each.textContent),
      ]),
    ).toEqual([
      [
        'ZYXW',
        '$5.00',
        '1 entry',
        'Not sorted yet',
        ['Not sorted yet', 'Groceries', 'Health'],
      ],
      ['ALDI', '$71.00', '2 entries', 'Groceries', ['Groceries', 'Health']],
    ]);
  });

  async function moveToHealth(): Promise<void> {
    fireEvent.change(await screen.findByLabelText(/^ZYXW/), {
      target: { value: 'Health' },
    });
    await press('Move to Health');
  }

  it('Given a shop, When it is moved to another category, Then the shop and the category are sent', async () => {
    // Given
    const sent = serve(shops);

    // When
    open('shops');
    await moveToHealth();

    // Then
    expect(await saved(sent)).toEqual([
      {
        method: 'PUT',
        path: 'shops',
        body: { shop: 'ZYXW', category: 'Health' },
      },
    ]);
  });

  it('Given shops where they belong, When they are listed, Then there is no button to move them', async () => {
    // Given
    serve(shops);

    // When
    open('shops');
    await screen.findByLabelText(/^ZYXW/);

    // Then
    expect(screen.queryByRole('button', { name: /^Move/ })).toBeNull();
  });

  it('Given a shop, When it was moved, Then the page says so and the keyboard goes on from there', async () => {
    // Given
    serve(shops);

    // When
    open('shops');
    await moveToHealth();
    await screen.findByText('ZYXW moved to Health.');

    // Then
    expect(screen.getByLabelText(/^ALDI/)).toHaveFocus();
  });

  it('Given the last shop in the list, When it was moved, Then the keyboard stays on it', async () => {
    // Given
    serve({
      ...shops,
      'GET shops': {
        ...shops['GET shops'],
        shops: shops['GET shops'].shops.slice(0, 1),
      },
    });

    // When
    open('shops');
    await moveToHealth();
    await screen.findByText('ZYXW moved to Health.');

    // Then
    expect(screen.getByLabelText(/^ZYXW/)).toHaveFocus();
  });

  it('Given a shop that was moved, When the list is fetched again, Then it shows what the server says', async () => {
    // Given
    serve(shops);

    // When
    open('shops');
    await moveToHealth();
    await screen.findByText('ZYXW moved to Health.');

    // Then
    expect(screen.getByLabelText(/^ZYXW/)).toHaveValue('Not sorted yet');
  });

  it('Given a shop that was moved, When the next move is refused, Then the page no longer says that it moved', async () => {
    // Given
    serve(shops);
    open('shops');
    await moveToHealth();
    await screen.findByText('ZYXW moved to Health.');

    // When
    serve({ ...shops, 'PUT shops': refusal(422, 'It is closed.') });
    await moveToHealth();
    await screen.findByRole('alert');

    // Then
    expect(screen.getByRole('status')).toBeEmptyDOMElement();
  });

  it('Given another category was chosen, When the old one is chosen again, Then there is nothing to move', async () => {
    // Given
    serve(shops);
    open('shops');
    const list = await screen.findByLabelText(/^ZYXW/);
    fireEvent.change(list, { target: { value: 'Health' } });

    // When
    fireEvent.change(list, { target: { value: 'Not sorted yet' } });

    // Then
    expect(screen.queryByRole('button', { name: /^Move/ })).toBeNull();
  });

  it('Given a move that is refused, When it comes back, Then the reason shows', async () => {
    // Given
    serve({ ...shops, 'PUT shops': refusal(422, 'It is closed.') });

    // When
    open('shops');
    await moveToHealth();

    // Then
    expect(await screen.findByRole('alert')).toHaveTextContent('It is closed.');
  });

  it('Given no spending, When the shops are listed, Then it says to add a bank file', async () => {
    // Given
    serve({ 'GET shops': { shops: [], categories: [] } });

    // When
    open('shops');

    // Then
    expect(
      await screen.findByText(/There is no spending yet/),
    ).toBeInTheDocument();
  });
});

describe('the way to a bank file', () => {
  for (const { isExample } of [{ isExample: true }, { isExample: false }]) {
    it(`Given example money is ${String(isExample)}, When spending shows, Then it says so only then`, async () => {
      // Given
      serve(answers([], isExample));

      // When
      open('spending/2026-11');

      // Then
      expect(await appears(/^This is example money/)).toBe(isExample);
    });

    it(`Given example money is ${String(isExample)}, When spending shows, Then adding your own is the last thing on the page`, async () => {
      // Given
      serve(answers([], isExample));

      // When
      open('spending/2026-11');
      await screen.findByText('Went out');

      // Then
      expect(screen.getByRole('main').lastElementChild).toHaveTextContent(
        'Add my bank transaction history',
      );
    });
  }
});
