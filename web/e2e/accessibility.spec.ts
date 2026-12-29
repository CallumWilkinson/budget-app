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
    // Before today in Melbourne as well, which is ahead of the test machine.
    const yesterday = new Date(Date.now() - 24 * 60 * 60 * 1000)
      .toISOString()
      .slice(0, 10);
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
    await page.getByRole('link', { name: 'How this app works' }).click();
    await page.getByText('What the app saves').waitFor();
    await check('How it works');
    await page.goBack();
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
    await page.getByRole('link', { name: '‹ Accounts' }).click();
    await page.getByText('New account').click();
    await page.getByLabel('This account').selectOption('yes');
    await openAccount(page, 'Card', '900.00');
    await page.getByRole('link', { name: /^Card/ }).click();
    await page.getByLabel('Paid each month').fill('100');
    await page.getByLabel('Interest a year').fill('19.9');
    await check('Card');
    await page.getByRole('link', { name: '‹ Accounts' }).click();
    await page.getByRole('link', { name: /^Everyday/ }).click();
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
    await page.getByRole('link', { name: 'Budget', exact: true }).click();
    await page.getByText('Start with the usual ones').waitFor();
    await check('Budget with no envelopes');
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
    await page.goto('/#/share-out');
    await page.getByLabel(/^Groceries/).waitFor();
    await check('Share out money');
    await page.getByRole('link', { name: /^‹/ }).click();
    await page.getByRole('link', { name: 'Goals' }).click();
    await check('Goals');
    await page.getByRole('link', { name: '‹ Budget' }).click();
    await page.getByRole('link', { name: 'Bills and pay' }).click();
    await page.getByLabel('Name').fill('Rent');
    await page.getByLabel('Amount, or your best guess').fill('500');
    await page.getByLabel('Paid from envelope').selectOption('Groceries');
    await page.getByLabel('Paid from account').selectOption('Everyday');
    await page.getByLabel('Next due').fill(yesterday);
    await check('New bill');
    await page.getByRole('button', { name: 'Add', exact: true }).click();
    await page.getByText('Was due').waitFor();
    await check('Bills');
    await page.getByRole('link', { name: 'See the next two months' }).click();
    await page.getByText(/^The lowest it gets/).waitFor();
    await check('Coming up');
    await page.getByRole('link', { name: '‹ Bills and pay' }).click();
    await page.getByRole('link', { name: /^Rent/ }).click();
    await page.getByText('Skip or stop').click();
    await check('Bill');
    await page.getByRole('link', { name: 'Budget', exact: true }).click();
    await page.getByRole('link', { name: 'Where the money went' }).click();
    await page.getByRole('heading', { name: 'Spent each month' }).waitFor();
    await check('Spending');
    await page.getByRole('link', { name: 'See a whole year' }).click();
    await page.getByText('Last financial year').waitFor();
    await check('Year');
    await page.getByRole('link', { name: 'Budget', exact: true }).click();
    await page.getByRole('link', { name: 'Look back to a date' }).click();
    await page.getByText('Unassigned money').waitFor();
    await check('Look back');
    await page.getByRole('link', { name: /^See everything/ }).click();
    await page.getByText('Added the bill Rent').waitFor();
    await check('What changed');
    await page.goto('/#/built');
    await page.getByRole('button', { name: 'Callum' }).click();
    await check('How it was built');

    // Then
    expect(problems).toEqual([]);
  });
}
