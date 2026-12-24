import type { Page } from '@playwright/test';

/** Signs up somebody new, so that each test has its own money. Returns their email. */
export async function signUp(page: Page): Promise<string> {
  const email = `${crypto.randomUUID()}@example.com`;

  await page.goto('/');
  await page.getByRole('button', { name: 'Create a new account' }).click();
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password').fill('correct horse battery');
  await page.getByRole('button', { name: 'Create account' }).click();
  await page.getByText('Start with a bank file').waitFor();

  return email;
}

export async function signIn(page: Page, email: string): Promise<void> {
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password').fill('correct horse battery');
  await page.getByRole('button', { name: 'Sign in' }).click();
}

export async function openAccount(
  page: Page,
  name: string,
  balance: string,
): Promise<void> {
  await page.getByRole('link', { name: 'Accounts', exact: true }).click();
  await page.getByLabel('Name').fill(name);
  await page.getByLabel('How much').fill(balance);
  await page.getByRole('button', { name: 'Add account' }).click();
  await page.getByRole('listitem').filter({ hasText: name }).waitFor();
}

export async function createEnvelope(
  page: Page,
  name: string,
  amount: string,
): Promise<void> {
  await page.getByRole('link', { name: 'Budget', exact: true }).click();
  await page.getByText('ready to assign').waitFor();
  const field = page.getByLabel('Name');

  // The form is folded away once there is an envelope.
  if (!(await field.isVisible())) {
    await page.getByText('New envelope').click();
  }

  await field.fill(name);
  await page.getByRole('button', { name: 'Create envelope' }).click();
  await page.getByRole('link', { name }).click();
  await page.getByLabel('Amount to put in').fill(amount);
  await page.getByRole('button', { name: 'Assign' }).click();
  await page.getByText(`Left$${amount}`).waitFor();
}

export async function spend(
  page: Page,
  envelope: string,
  amount: string,
  description: string,
): Promise<void> {
  await page.getByRole('link', { name: 'Add', exact: true }).click();
  await page.getByLabel('Amount', { exact: true }).fill(amount);
  await page.getByLabel('Envelope').selectOption(envelope);
  await page.getByLabel('Description').fill(description);
  await page.getByRole('button', { name: 'Save' }).click();
  await page.getByText('Saved.').waitFor();
}
