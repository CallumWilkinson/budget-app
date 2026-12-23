import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { createEnvelope, openAccount, signUp, spend } from './household.ts';

for (const colorScheme of ['light', 'dark'] as const) {
  test(`Given ${colorScheme} mode, When every screen is checked, Then axe finds no accessibility problems`, async ({
    page,
  }) => {
    // Given
    await page.emulateMedia({ colorScheme });
    const problems: string[] = [];
    const check = async (screen: string) => {
      const { violations } = await new AxeBuilder({ page }).analyze();
      problems.push(...violations.map(({ help }) => `${screen}: ${help}`));
    };

    // When
    await page.goto('/');
    await page.getByLabel('Email').waitFor();
    await check('Sign in');
    await signUp(page);
    await check('Empty budget');
    await openAccount(page, 'Everyday', '1000.00');
    await check('Accounts');
    await page.getByRole('link', { name: 'Share this budget' }).click();
    await page.getByRole('button', { name: 'Make an invite link' }).click();
    await page.getByLabel('Invite link').waitFor();
    await check('Share');
    await page.getByRole('link', { name: '‹ Accounts' }).click();
    await page.getByRole('link', { name: 'Change password' }).click();
    await page.getByLabel('Current password').waitFor();
    await check('Change password');
    await page.getByRole('link', { name: '‹ Accounts' }).click();
    await page.getByRole('link', { name: /^Everyday/ }).click();
    await page.getByRole('button', { name: 'Close account' }).waitFor();
    await check('Account');
    await page.getByRole('link', { name: 'Import from your bank' }).click();
    await page.getByLabel('CSV file').setInputFiles({
      name: 'bank.csv',
      mimeType: 'text/csv',
      buffer: Buffer.from('01/01/2020,-45.50,Aldi'),
    });
    await check('Choose a bank file');
    await page.getByRole('button', { name: 'Read the file' }).click();
    await page.getByRole('button', { name: 'Import', exact: true }).waitFor();
    await check('Import');
    await createEnvelope(page, 'Groceries', '20.00');
    await check('Envelope');
    await spend(page, 'Groceries', '45.50', 'Fruit and veg');
    await check('Add');
    await page.getByRole('link', { name: 'Activity', exact: true }).click();
    await page.getByText('Fruit and veg').click();
    await check('Activity');
    await page
      .getByRole('link', { name: 'Find an entry from any month' })
      .click();
    await page
      .getByLabel('A description, envelope, account or amount')
      .fill('veg');
    await page.getByRole('button', { name: 'Find' }).click();
    await page.getByText('Fruit and veg').click();
    await check('Find');
    await page.getByRole('link', { name: 'Budget', exact: true }).click();
    await page.getByText('Overspent').waitFor();
    await check('Budget');
    await page.getByRole('link', { name: 'Where the money went' }).click();
    await page.getByRole('heading', { name: 'Spent each month' }).waitFor();
    await check('Spending');
    await page.getByRole('link', { name: 'Budget', exact: true }).click();
    await page.getByRole('link', { name: 'Look back to a date' }).click();
    await page.getByText('Unassigned money').waitFor();
    await check('Look back');

    // Then
    expect(problems).toEqual([]);
  });
}
