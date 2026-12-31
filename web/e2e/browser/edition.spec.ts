import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page, type Request } from '@playwright/test';
import { readFile } from 'node:fs/promises';
import { openFromMore } from '../household.ts';

const bankFile = [
  'Date,Description,Amount',
  '01/12/2026,BAKERY,-12.50',
  '02/12/2026,CINEMA,-31.00',
].join('\n');

async function openApp(page: Page): Promise<void> {
  // Without a page in the address, because the browser wouldn't load the app again for one.
  await page.goto('/');
  await page.getByRole('link', { name: /^(Go to the app|Spending)$/ }).click();
  await page.getByText('Went out').waitFor();
}

/** Waits until the browser has its own copy of the app, and uses it. */
async function keepApp(page: Page): Promise<void> {
  // These tests' types are for Node, which has a navigator without this.
  await page.waitForFunction(
    () =>
      (navigator as unknown as { serviceWorker: { controller: unknown } })
        .serviceWorker.controller,
  );
}

async function spend(page: Page, amount: string, on: string): Promise<void> {
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
  await page.getByRole('link', { name: 'Add an entry' }).click();
  await page.getByLabel('Amount', { exact: true }).fill(amount);
  await page.getByLabel('Envelope').selectOption('Groceries');
  await page.getByLabel('Description').fill(on);
  await page.getByRole('button', { name: 'Save' }).click();
  await page.getByText('Saved.').waitFor();
}

async function openBackups(page: Page): Promise<void> {
  await openFromMore(page, 'Back up or restore');
}

async function downloadCopy(page: Page): Promise<string> {
  await openBackups(page);
  const waiting = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Download a copy' }).click();

  return readFile(await (await waiting).path(), 'utf8');
}

async function restoreCopy(page: Page, copy: string): Promise<void> {
  await openBackups(page);
  await page.getByLabel('Your copy').setInputFiles({
    name: 'budget.txt',
    mimeType: 'text/plain',
    buffer: Buffer.from(copy),
  });
  await page.getByRole('button', { name: 'Replace with this copy' }).click();
}

async function previewBankFile(page: Page): Promise<void> {
  await openFromMore(page, 'Check a bank file');
  await page.getByRole('link', { name: 'Everyday' }).click();
  await page.locator('input[type=file]').setInputFiles({
    name: 'bank.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(bankFile),
  });
  await page.getByRole('button', { name: 'Read the file' }).click();
}

/** The addresses that the browser's own copy of the app didn't answer. */
async function leftTheBrowser(asked: Request[]): Promise<string[]> {
  const answers = await Promise.all(
    asked
      .filter((request) => !request.url().startsWith('blob:'))
      .map(async (request) => ({
        address: request.url(),
        isCopy: (await request.response())?.fromServiceWorker(),
      })),
  );

  return answers.filter(({ isCopy }) => !isCopy).map(({ address }) => address);
}

/** What "clear site data" does to the budget. */
async function clearData(page: Page): Promise<void> {
  await page.evaluate(
    `new Promise((done) => {
      indexedDB.deleteDatabase('budget-ledger').onsuccess = done;
    }).then(() => null)`,
  );
}

async function showActivity(page: Page): Promise<void> {
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
}

test('Given a first visit, When the app opens, Then it shows example money without signing in', async ({
  page,
}) => {
  // Given
  await page.goto('/');

  // When
  await page.getByRole('link', { name: 'Go to the app' }).click();

  // Then
  await expect(page.getByRole('link', { name: 'Groceries' })).toBeVisible();
});

for (const { from, to } of [
  { from: 'another page', to: 'Budget' },
  { from: 'the same page', to: 'Spending' },
]) {
  test(`Given the menu is open on ${from}, When ${to} is tapped in it, Then that page shows without the menu`, async ({
    page,
  }) => {
    // Given
    await openApp(page);
    await page.getByRole('button', { name: 'Menu' }).click();
    const menu = page.getByRole('navigation', { name: 'Menu' });

    // When
    await menu.getByRole('link', { name: to }).click();
    await menu.waitFor({ state: 'hidden' });

    // Then
    await expect(
      page.getByRole('link', { name: to, exact: true }),
    ).toHaveAttribute('aria-current', 'true');
  });
}

test('Given the menu is open, When the browser goes back, Then the menu is gone', async ({
  page,
}) => {
  // Given
  await openApp(page);
  await page.getByRole('link', { name: 'Budget', exact: true }).click();
  await page.getByText('ready to assign').waitFor();
  await page.getByRole('button', { name: 'Menu' }).click();

  // When
  await page.goBack();
  await page.getByText('Went out').waitFor();

  // Then
  await expect(page.getByRole('navigation', { name: 'Menu' })).toBeHidden();
});

test('Given a first visit, When the internet is turned off and a bank file is added, Then it still shows where the money went', async ({
  page,
  context,
}) => {
  // Given
  await page.goto('/');
  await page.getByRole('link', { name: 'Go to the app' }).waitFor();

  // When
  await context.setOffline(true);
  await addBankFile(page, bankFile);

  // Then
  await expect(page.getByRole('link', { name: /^Eating out/ })).toContainText(
    '$12.50',
  );
});

test('Given the app is open, When a bank file is added, Then the counter still says that nothing was sent', async ({
  page,
}) => {
  // Given
  await page.goto('/');

  // When
  await addBankFile(page, bankFile);

  // Then
  await expect(page.getByText(/^Sent to the internet/)).toHaveText(
    'Sent to the internet: 0',
  );
});

test('Given the app is open, When a page sends something, Then the counter shows it', async ({
  page,
}) => {
  // Given
  await openApp(page);

  // When
  await page.evaluate(() =>
    (
      navigator as unknown as {
        sendBeacon: (address: string, text: string) => boolean;
      }
    ).sendBeacon('usage', 'My spending'),
  );

  // Then
  await expect(page.getByText(/^Sent to the internet/)).toHaveText(
    'Sent to the internet: 1',
  );
});

test('Given a second visit, When the internet is off, Then the app still opens', async ({
  page,
  context,
}) => {
  // Given
  await openApp(page);
  await keepApp(page);

  // When
  await context.setOffline(true);
  await page.reload();

  // Then
  await expect(page.getByText('Went out')).toBeVisible();
});

test('Given the app is open, When a bank file is read and spending is saved, Then nothing is sent anywhere', async ({
  page,
  context,
}) => {
  // Given
  await openApp(page);
  await keepApp(page);
  const asked: Request[] = [];
  context.on('request', (request) => asked.push(request));

  // When
  await openApp(page);
  await previewBankFile(page);
  await page.getByText('CINEMA').waitFor();
  await spend(page, '12.34', 'Secret purchase');
  await downloadCopy(page);
  await addBankFile(page, bankFile);

  // Then
  expect(await leftTheBrowser(asked)).toEqual([]);
});

test('Given the app is open, When a page tries to reach another site, Then the browser refuses', async ({
  page,
}) => {
  // Given
  await openApp(page);
  const refused = page.waitForEvent('console', (message) =>
    message.text().includes('Content Security Policy'),
  );

  // When
  await page.evaluate(() => fetch('https://example.com').catch(() => null));

  // Then
  expect((await refused).text()).toContain("connect-src 'self'");
});

test('Given saved spending, When the app is closed and opened again, Then the spending is still there', async ({
  page,
  context,
}) => {
  // Given
  await openApp(page);
  await spend(page, '12.34', 'New lamp');
  await page.close();

  // When
  const later = await context.newPage();
  await openApp(later);
  await showActivity(later);

  // Then
  await expect(later.getByText('New lamp')).toBeVisible();
});

test('Given the app in two tabs, When both save spending, Then neither loses the other’s', async ({
  page,
  context,
}) => {
  // Given
  const other = await context.newPage();
  await openApp(page);
  await openApp(other);

  // When
  await page.bringToFront();
  await spend(page, '1.00', 'First tab');
  await other.bringToFront();
  await spend(other, '2.00', 'Second tab');
  await showActivity(other);

  // Then
  await expect(
    other.getByRole('listitem').filter({ hasText: /First tab|Second tab/ }),
  ).toHaveCount(2);
});

test('Given the app in two tabs, When the browser’s data is cleared and one reloads, Then the other sees the new budget too', async ({
  page,
  context,
}) => {
  // Given
  const other = await context.newPage();
  await openApp(page);
  await openApp(other);
  await clearData(page);
  await page.bringToFront();
  await openApp(page);

  // When
  await other.bringToFront();
  await spend(other, '2.00', 'Second tab');
  await other.reload();
  await showActivity(other);

  // Then
  await expect(other.getByText('Second tab')).toBeVisible();
});

test('Given a copy of a budget, When another browser uses it, Then it has the same spending', async ({
  page,
  browser,
}) => {
  // Given
  await openApp(page);
  await spend(page, '12.34', 'New lamp');
  const copy = await downloadCopy(page);

  // When
  const another = await browser.newContext();
  const theirs = await another.newPage();
  await openApp(theirs);
  // Windows ends lines in its own way.
  await restoreCopy(theirs, copy.replaceAll('\n', '\r\n'));
  await theirs.getByText('This is the budget from your copy').waitFor();
  await showActivity(theirs);

  // Then
  await expect(theirs.getByText('New lamp')).toBeVisible();
});

async function addBankFile(page: Page, ...lines: string[]): Promise<void> {
  await page.goto('/#/bank-file');
  await page.getByLabel('CSV file').setInputFiles({
    name: 'bank.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(lines.join('\n')),
  });
  await page.getByRole('button', { name: 'Show where my money went' }).click();
  await page.getByText('Went out').waitFor();
}

test('Given a first visit, When three months from a bank are dropped in, Then the last one shows spending by category', async ({
  page,
}) => {
  // Given
  await openApp(page);

  // When
  await addBankFile(
    page,
    '05/09/2026,-10.00,WOOLWORTHS 3187 RICHMOND',
    '05/10/2026,-40.00,WOOLWORTHS 3187 RICHMOND',
    '04/11/2026,-18.50,SQ *THE CORNER CAFE',
    '05/11/2026,-60.00,WOOLWORTHS 3187 RICHMOND',
    '06/11/2026,-20.00,COLES 0456 HAWTHORN',
  );

  // Then
  await expect(page.getByRole('link', { name: /in October 2026$/ })).toHaveText(
    [/^Groceries\$80\.00\$40\.00/, /^Eating out\$18\.50\$0\.00/],
  );
});

test('Given a bank file, When the balance after it is typed, Then that much is ready to assign', async ({
  page,
}) => {
  // Given
  await openApp(page);
  await addBankFile(
    page,
    '05/10/2026,-40.00,WOOLWORTHS 3187 RICHMOND',
    '05/11/2026,-60.00,WOOLWORTHS 3187 RICHMOND',
    '06/11/2026,1000.00,SALARY ACME',
  );

  // When
  await page.getByRole('link', { name: 'Budget', exact: true }).click();
  await page.getByLabel('How much').fill('2500');
  await page.getByRole('button', { name: 'Start my budget' }).click();

  // Then
  await expect(page.getByRole('main')).toContainText(
    /\$2,500\.00\s*ready to assign/,
  );
});

test('Given a shop in the wrong place, When it is moved, Then the next file’s spending there follows', async ({
  page,
}) => {
  // Given
  await openApp(page);
  await addBankFile(page, '05/10/2026,-40.00,ZYXW 12');

  // When
  await page.getByRole('link', { name: /Sort your shops/ }).click();
  await page.getByLabel(/^ZYXW/).selectOption('Health');
  await page.getByRole('button', { name: 'Move to Health' }).click();
  await page
    .getByRole('button', { name: 'Move to Health' })
    .waitFor({ state: 'detached' });
  await addBankFile(page, '05/11/2026,-60.00,ZYXW 34');

  // Then
  await expect(page.getByRole('link', { name: /in October 2026$/ })).toHaveText(
    [/^Health\$60\.00\$40\.00/],
  );
});

const damages = [
  { file: 'something else', damage: () => 'My shopping list' },
  { file: 'empty', damage: () => '' },
  {
    file: 'cut off',
    damage: (copy: string) => copy.split('\n').slice(0, 10).join('\n'),
  },
];

for (const { file, damage } of damages) {
  test(`Given a file that is ${file}, When it is used as a copy, Then the budget stays as it was`, async ({
    page,
  }) => {
    // Given
    await openApp(page);
    await spend(page, '12.34', 'New lamp');
    const copy = await downloadCopy(page);

    // When
    await restoreCopy(page, damage(copy));
    await page.getByRole('alert').waitFor();
    await page.reload();
    await showActivity(page);

    // Then
    await expect(page.getByText('New lamp')).toBeVisible();
  });
}

test('Given a budget, When everything is deleted, Then the example money is back', async ({
  page,
}) => {
  // Given
  await openApp(page);
  await spend(page, '12.34', 'New lamp');
  await openBackups(page);

  // When
  await page.getByText('Delete this budget from this browser').click();
  await page.getByRole('button', { name: 'Delete everything' }).click();
  await page.getByText('Deleted.').waitFor();
  await showActivity(page);
  await page.getByRole('listitem').first().waitFor();

  // Then
  await expect(page.getByText('New lamp')).toHaveCount(0);
});

const pages = [
  { name: 'spending', shows: 'Went out' },
  { name: 'more', shows: 'Download a spreadsheet' },
  { name: 'bank-file', shows: 'CSV file' },
  { name: 'shops', shows: 'Choose where a shop belongs' },
  { name: 'backup', shows: 'Your copy' },
  { name: 'home', shows: 'Go to the app' },
  { name: 'why', shows: 'Why I built this' },
  { name: 'private', shows: 'Check it yourself' },
  { name: 'how', shows: 'What the app saves' },
  { name: 'built', shows: 'Guess who stopped it' },
];

for (const { name, shows } of pages) {
  test(`Given the ${name} page, When it is checked for accessibility, Then there are no problems`, async ({
    page,
  }) => {
    // Given
    await page.goto(`/#/${name}`);
    await page.getByText(shows).first().waitFor();

    // When
    const { violations } = await new AxeBuilder({ page }).analyze();

    // Then
    expect(violations).toEqual([]);
  });
}

test('Given the app is open, When an entry as long as a bank writes them is saved, Then the page is no wider than the phone', async ({
  page,
}) => {
  // Given
  await openApp(page);

  // When
  await spend(
    page,
    '40.00',
    'DIRECT DEBIT 998441 GREATER WESTERN COMMUNITY CHILDCARE CENTRE INVOICE 12',
  );
  await page.getByRole('link', { name: /CHILDCARE/ }).waitFor();

  // Then
  await expect(page.locator('html')).toHaveJSProperty(
    'scrollWidth',
    page.viewportSize()?.width,
  );
});

async function openHowWithLargeText(page: Page): Promise<void> {
  await page.setViewportSize({ width: 320, height: 640 });
  await page.goto('/#/how');
  await page.evaluate(`document.documentElement.style.fontSize = '200%'`);
}

test('Given a narrow phone with text twice as large, When the page on how the app works opens, Then its model fits in its card', async ({
  page,
}) => {
  // Given
  await openHowWithLargeText(page);

  // When
  const card = page.locator('.card').filter({ hasText: 'Look back' });

  // Then
  // The phone's 320 pixels without the page's margins and the card's border.
  await expect(card).toHaveJSProperty('scrollWidth', 254);
});

test('Given a narrow phone with text twice as large, When the page on how the app works opens, Then the words in its drawing fit in their box', async ({
  page,
}) => {
  // Given
  await openHowWithLargeText(page);

  // When
  const words = await page.getByText('Domain: every money rule').boundingBox();
  const box = await page.locator('.layers .core').boundingBox();

  // Then
  expect(words?.width).toBeLessThan(box?.width ?? 0);
});
