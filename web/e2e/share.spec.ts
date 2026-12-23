import { expect, test } from '@playwright/test';
import { openAccount, signUp } from './household.ts';

test('Given a budget, When somebody joins it with an invite link, Then they see the same money', async ({
  page,
  browser,
}) => {
  // Given
  await signUp(page);
  await openAccount(page, 'Everyday', '100.00');
  await page.getByRole('link', { name: 'Share this budget' }).click();
  await page.getByRole('button', { name: 'Make an invite link' }).click();
  const link = await page.getByLabel('Invite link').inputValue();
  const partner = await (await browser.newContext()).newPage();

  // When
  await partner.goto(link);
  await partner.getByLabel('Email').fill(`${crypto.randomUUID()}@example.com`);
  await partner.getByLabel('Password').fill('correct horse battery');
  await partner.getByRole('button', { name: 'Create account' }).click();

  // Then
  await expect(partner.getByText('$100.00')).toBeVisible();
});
