import { expect, test } from '@playwright/test';
import {
  createEnvelope,
  openAccount,
  signIn,
  signUp,
  spend,
} from './household.ts';

test('Given somebody new, When they add an account, fill an envelope and spend from it, Then the envelope shows what is left', async ({
  page,
}) => {
  // Given
  await signUp(page);

  // When
  await openAccount(page, 'Everyday', '1000.00');
  await createEnvelope(page, 'Groceries', '250.00');
  await spend(page, 'Groceries', '45.50', 'Fruit and veg');
  await page.getByRole('link', { name: 'Budget', exact: true }).click();

  // Then
  await expect(page.getByRole('main')).toContainText(
    '$750.00ready to assignGroceries$204.50$45.50 spent of $250.00',
  );
});

test('Given two envelopes, When money is moved from one to the other, Then both change and nothing is lost', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '1000.00');
  await createEnvelope(page, 'Groceries', '250.00');
  await createEnvelope(page, 'Holiday', '100.00');

  // When
  await page.getByLabel('Amount to take out').fill('30');
  await page.getByRole('combobox', { name: 'To' }).selectOption('Groceries');
  await page.getByRole('button', { name: 'Move' }).click();
  await page.getByText('Left$70.00').waitFor();
  await page.getByRole('link', { name: 'Budget', exact: true }).click();

  // Then
  await expect(page.getByRole('main')).toContainText(
    '$650.00ready to assignShare it outGroceries$280.00$0.00 spent of $280.00Holiday$70.00',
  );
});

test('Given a mistaken entry, When it is undone, Then the account has its money back', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '1000.00');
  await createEnvelope(page, 'Groceries', '250.00');
  await spend(page, 'Groceries', '45.50', 'Oops');

  // When
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
  await page.getByText('Oops').click();
  await page.getByRole('button', { name: 'Undo this entry' }).click();
  await page.getByText('Nothing recorded this month.').waitFor();
  await page.getByRole('link', { name: 'Accounts', exact: true }).click();

  // Then
  await expect(page.getByRole('listitem')).toHaveText('Everyday$1,000.00');
});

test('Given a wrong amount, When the entry is fixed, Then the activity shows only the right one', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '1000.00');
  await createEnvelope(page, 'Groceries', '250.00');
  await spend(page, 'Groceries', '45.50', 'Fruit');

  // When
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
  await page.getByText('Fruit').click();
  await page.getByRole('link', { name: 'Fix this entry' }).click();
  await page.getByLabel('Amount', { exact: true }).fill('54.50');
  await page.getByRole('button', { name: 'Save' }).click();

  // Then
  await expect(page.getByRole('listitem')).toContainText('Fruit-$54.50');
});

test('Given not enough unassigned money, When too much is put in an envelope, Then the app says why it can’t', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '100.00');
  await createEnvelope(page, 'Groceries', '60.00');

  // When
  await page.getByLabel('Amount to put in').fill('40.01');
  await page.getByRole('button', { name: 'Assign' }).click();

  // Then
  await expect(page.getByRole('alert')).toHaveText(
    "You don't have that much unassigned money.",
  );
});

test('Given saved money, When the person signs out and back in, Then it is still there', async ({
  page,
}) => {
  // Given
  const email = await signUp(page);
  await openAccount(page, 'Everyday', '1000.00');

  // When
  await page.getByRole('button', { name: 'Sign out' }).click();
  await signIn(page, email);

  // Then
  await expect(page.getByRole('listitem')).toHaveText('Everyday$1,000.00');
});

test('Given an account opened today, When looking back to a typed earlier day, Then there were no accounts yet', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '100.00');
  await page.getByRole('link', { name: 'Budget', exact: true }).click();
  await page.getByRole('link', { name: 'Look back to a date' }).click();

  // When
  await page.getByLabel('Day', { exact: true }).pressSequentially('10042025');
  await page.getByRole('button', { name: 'Show' }).click();

  // Then
  await expect(page.getByText('There were no accounts yet.')).toBeVisible();
});

test('Given an account that doesn’t match the bank, When it is corrected, Then the difference is in today’s activity', async ({
  page,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '100.00');
  await page.getByRole('link', { name: 'Everyday' }).click();

  // When
  await page.getByLabel('How much').fill('85.50');
  await page.getByRole('button', { name: 'Match the bank' }).click();
  await page.getByText('$85.50').waitFor();
  await page.getByRole('link', { name: 'Activity' }).click();
  await page.getByText('Find an entry from any month').waitFor();

  // Then
  await expect(page.getByRole('listitem')).toContainText('Correction-$14.50');
});
