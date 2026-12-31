import { chromium, expect, test as base, type Page } from '@playwright/test';
import { spawn, type ChildProcess } from 'node:child_process';
import { mkdtemp, readFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const program = '../artifacts/windows/BudgetLedger.Windows.exe';
const port = '9222';

interface WindowsApp {
  open: () => Promise<Page>;
  close: () => Promise<void>;
  /** What the app wrote to its file. */
  readBudget: () => Promise<string>;
}

/** The real program, with a folder of its own so that every test starts with nothing saved. */
const test = base.extend<{ app: WindowsApp }>({
  // eslint-disable-next-line no-empty-pattern
  app: async ({}, use) => {
    const folder = await mkdtemp(join(tmpdir(), 'budget-'));
    let running: ChildProcess | undefined;

    const close = async () => {
      const closed = new Promise((resolve) => running?.once('exit', resolve));
      running?.kill();
      await closed;
      running = undefined;
    };

    await use({
      open: async () => {
        running = spawn(program, {
          env: {
            ...process.env,
            LOCALAPPDATA: folder,
            WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS: `--remote-debugging-port=${port}`,
          },
        });
        running.on('exit', (code) => console.log('exit', code));
        running.stderr?.on('data', (d) => console.log(String(d)));
        let tries = 60;
        for (;;) {
          try {
            const browser = await chromium.connectOverCDP(`http://127.0.0.1:${port}`);
            const page = browser.contexts()[0]?.pages()[0];
            if (page) return page;
          } catch (error) {
            if (--tries === 0) throw error;
          }
          await new Promise((resolve) => setTimeout(resolve, 500));
        }
      },
      close,
      readBudget: () => readFile(join(folder, 'Budget Ledger', 'budget.txt'), 'utf8'),
    });

    if (running) await close();
  },
});

test('Given a new computer, When the app opens, Then it shows example money', async ({ app }) => {
  // Given
  const page = await app.open();
  page.on('console', (m) => console.log(m.text()));
  page.on('request', (r) => console.log(r.url()));

  // When
  await page.getByRole('link', { name: 'Go to the app' }).click();
  await page.getByText('Went out').waitFor();
  await page.screenshot({ path: 'playwright-report/app.png' });
  console.log((await app.readBudget()).split('\n').length, await page.evaluate(() => [location.href, innerWidth, innerHeight, navigator.userAgent]));

  // Then
  await expect(page.getByRole('link', { name: 'Groceries' })).toBeVisible();
});
