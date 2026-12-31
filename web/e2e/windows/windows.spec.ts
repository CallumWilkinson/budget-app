import {
  expect,
  test as base,
  type BrowserType,
  type Page,
} from '@playwright/test';
import { execFileSync, spawn, type ChildProcess } from 'node:child_process';
import { once } from 'node:events';
import { mkdtemp } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { setTimeout } from 'node:timers/promises';
import {
  bankFile,
  chooseBankFile,
  downloadCopy,
  restoreCopy,
  showActivity,
  spend,
} from '../without-server.ts';

const program = '../artifacts/windows/BudgetLedger.Windows.exe';
const debugging = 'http://127.0.0.1:9222';

interface WindowsApp {
  open: () => Promise<Page>;
  close: () => Promise<void>;
}

/** It takes a moment before the window can be asked for its page, so this tries for up to 25 seconds. */
async function findPage(chromium: BrowserType): Promise<Page> {
  for (let tries = 0; tries < 50; tries++) {
    const browser = await chromium
      .connectOverCDP(debugging)
      .catch(() => undefined);
    const page = browser?.contexts()[0]?.pages()[0];

    if (page) {
      return page;
    }

    await browser?.close();
    await setTimeout(500);
  }

  throw new Error(
    `The window has no page at ${debugging}. Windows ignores the setting that opens it for administrators (see the windows job in ci.yml).`,
  );
}

/** The real program, which keeps its files in a new folder for each test. */
const test = base.extend<{ app: WindowsApp }>({
  app: async ({ playwright }, provide) => {
    const folder = await mkdtemp(join(tmpdir(), 'budget-'));
    let running: ChildProcess | undefined;
    let page: Page | undefined;

    const start = () => {
      running = spawn(program, {
        env: {
          ...process.env,
          LOCALAPPDATA: folder,
          WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS: '--remote-debugging-port=9222',
        },
      });
    };

    const close = async () => {
      if (running) {
        // Playwright lets go of the window first, or it fails when the window disappears.
        await page?.context().browser()?.close();
        const closed = once(running, 'exit');
        // Asks it to close, as the cross in the corner of its window does.
        execFileSync('taskkill', ['/pid', String(running.pid)]);
        await closed;
        running = undefined;
      }
    };

    await provide({
      open: async () => {
        start();
        page = await findPage(playwright.chromium);
        await page
          .getByRole('link', { name: /^(Go to the app|Spending)$/ })
          .click();
        await page.getByText('Went out').waitFor();

        return page;
      },
      close,
    });
    await close();
  },
});

async function addBankFile(page: Page): Promise<void> {
  await page.getByRole('link', { name: 'Spending', exact: true }).click();
  await page
    .getByRole('link', { name: 'Add my bank transaction history' })
    .click();
  await chooseBankFile(page, bankFile);
}

test('Given a computer without a budget, When the app opens, Then it shows example money', async ({
  app,
}) => {
  // Given
  const groceries = { name: 'Groceries' };

  // When
  const page = await app.open();

  // Then
  await expect(page.getByRole('link', groceries)).toBeVisible();
});

test('Given a bank file was added, When the app is closed and opened again, Then its spending is still there', async ({
  app,
}) => {
  // Given
  const page = await app.open();
  await addBankFile(page);
  await app.close();

  // When
  const later = await app.open();
  await showActivity(later);
  // The list has only this month, and the bank file is from December 2026.
  await later
    .getByRole('link', { name: 'Find an entry from any month' })
    .click();
  await later.getByRole('searchbox').fill('CINEMA');
  await later.getByRole('button', { name: 'Find', exact: true }).click();

  // Then
  await expect(
    later.getByRole('listitem').filter({ hasText: 'CINEMA' }),
  ).toHaveCount(1);
});

test('Given the app is open, When spending is saved and a bank file is added, Then the pages ask for nothing outside the app', async ({
  app,
}) => {
  // Given
  const page = await app.open();
  const asked: string[] = [];
  page.context().on('request', (request) => asked.push(request.url()));

  // When
  await page.reload();
  await spend(page, '12.34', 'Secret purchase');
  await downloadCopy(page);
  await addBankFile(page);

  // Then
  expect(
    asked.filter(
      (address) =>
        !address.startsWith(new URL('.', page.url()).href) &&
        !address.startsWith('edge://'), // the small window that shows the download
    ),
  ).toEqual([]);
});

test('Given a copy from the browser edition, When the Windows app uses it, Then it has the same spending', async ({
  app,
  page: browserPage,
}) => {
  // Given
  await browserPage.goto('/');
  await browserPage.getByRole('link', { name: 'Go to the app' }).click();
  await spend(browserPage, '12.34', 'New lamp');
  const copy = await downloadCopy(browserPage);

  // When
  const page = await app.open();
  await restoreCopy(page, copy);
  await page.getByText('This is the budget from your copy').waitFor();
  await showActivity(page);

  // Then
  await expect(page.getByText('New lamp')).toBeVisible();
});

test('Given a copy from the Windows app, When the browser edition uses it, Then it has the same spending', async ({
  app,
  page: browserPage,
}) => {
  // Given
  const page = await app.open();
  await spend(page, '12.34', 'New lamp');
  const copy = await downloadCopy(page);

  // When
  await browserPage.goto('/');
  await browserPage.getByRole('link', { name: 'Go to the app' }).click();
  await restoreCopy(browserPage, copy);
  await browserPage.getByText('This is the budget from your copy').waitFor();
  await showActivity(browserPage);

  // Then
  await expect(browserPage.getByText('New lamp')).toBeVisible();
});

test('Given the app is open, When a link to a website is followed, Then the window stays in the app', async ({
  app,
}) => {
  // Given
  const page = await app.open();
  await page.getByRole('link', { name: /^Sent to the internet/ }).click();
  await page.getByText('More ways to check').click();

  // When
  const website = page
    .waitForURL('https://github.com/**', { waitUntil: 'commit', timeout: 5000 })
    .catch(() => 'never came');
  await page.getByRole('link', { name: 'read the code' }).click();

  // Then
  expect(await website).toBe('never came');
});
