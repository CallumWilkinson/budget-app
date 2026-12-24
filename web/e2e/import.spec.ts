import { expect, test } from '@playwright/test';
import { createEnvelope, openAccount, signUp } from './household.ts';

test('Given a bank’s file from today, When it is imported, Then the spending comes out of the chosen envelope', async ({
  page,
}) => {
  // Given
  const today = new Date().toLocaleDateString('en-AU', {
    timeZone: 'Australia/Melbourne',
  });
  await signUp(page);
  await openAccount(page, 'Everyday', '1000.00');
  await createEnvelope(page, 'Groceries', '250.00');

  // When
  await page.getByRole('link', { name: 'Accounts', exact: true }).click();
  await page.getByRole('link', { name: /^Everyday/ }).click();
  await page.getByRole('link', { name: 'Import from your bank' }).click();
  await page.getByLabel('CSV file').setInputFiles({
    name: 'bank.csv',
    mimeType: 'text/csv',
    buffer: Buffer.from(`${today},"-45.50","ALDI STORES","954.50"`),
  });
  await page.getByRole('button', { name: 'Read the file' }).click();
  await page.getByRole('combobox').selectOption('Groceries');
  await page.getByRole('button', { name: 'Import' }).click();
  await page.getByText('Find an entry from any month').waitFor();
  await page.getByRole('link', { name: 'Budget', exact: true }).click();

  // Then
  await expect(page.getByRole('main')).toContainText(
    'Groceries$204.50$45.50 spent of $250.00',
  );
});
