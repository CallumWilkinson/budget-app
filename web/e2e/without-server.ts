import type { Page } from '@playwright/test';
import { readFile } from 'node:fs/promises';
import { openFromMore } from './household.ts';

/** What the tests of the browser edition and of the Windows app both do. */

export const bankFile = [
  'Date,Description,Amount',
  '01/12/2026,BAKERY,-12.50',
  '02/12/2026,CINEMA,-31.00',
].join('\n');

export async function spend(
  page: Page,
  amount: string,
  on: string,
): Promise<void> {
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
  await page.getByRole('link', { name: 'Add an entry' }).click();
  await page.getByLabel('Amount', { exact: true }).fill(amount);
  await page.getByLabel('Envelope').selectOption('Groceries');
  await page.getByLabel('Description').fill(on);
  await page.getByRole('button', { name: 'Save' }).click();
  await page.getByText('Saved.').waitFor();
}

export async function openBackups(page: Page): Promise<void> {
  await openFromMore(page, 'Back up or restore');
}

export async function downloadCopy(page: Page): Promise<string> {
  await openBackups(page);
  const waiting = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Download a copy' }).click();

  return readFile(await (await waiting).path(), 'utf8');
}

export async function restoreCopy(page: Page, copy: string): Promise<void> {
  await openBackups(page);
  await page.getByLabel('Your copy').setInputFiles({
    name: 'budget.txt',
    mimeType: 'text/plain',
    buffer: Buffer.from(copy),
  });
  await page.getByRole('button', { name: 'Replace with this copy' }).click();
}

export async function showActivity(page: Page): Promise<void> {
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
}

export async function chooseBankFile(page: Page, text: string): Promise<void> {
  await page.getByLabel('CSV file').setInputFiles({
    name: 'bank.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(text),
  });
  await page.getByRole('button', { name: 'Show where my money went' }).click();
  await page.getByText('Went out').waitFor();
}
