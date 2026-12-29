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

/** Opens a page that the More tab lists, by the start of its name. */
export async function openFromMore(page: Page, name: string): Promise<void> {
  await page.getByRole('link', { name: 'More', exact: true }).click();
  await page.getByRole('link', { name: new RegExp(`^${name}`) }).click();
  await page
    .getByRole('heading', { name: 'More', exact: true })
    .waitFor({ state: 'hidden' });
}

export async function openAccount(
  page: Page,
  name: string,
  balance: string,
  isOwed = false,
): Promise<void> {
  await openFromMore(page, 'Accounts');
  await page.getByText('in all accounts').waitFor();
  await unfold(page, 'New account');
  await page.getByLabel('Name').fill(name);

  if (isOwed) {
    await page.getByLabel('This account').selectOption('yes');
  }

  await page.getByLabel('How much').fill(balance);
  await page.getByRole('button', { name: 'Add account' }).click();
  await page.getByRole('listitem').filter({ hasText: name }).waitFor();
}

/** Opens a form for something new, which is folded away once there is one. */
async function unfold(page: Page, name: string): Promise<void> {
  if (!(await page.getByLabel('Name').isVisible())) {
    await page.getByText(name).click();
  }
}

export async function createEnvelope(
  page: Page,
  name: string,
  amount: string,
): Promise<void> {
  await page.getByRole('link', { name: 'Budget', exact: true }).click();
  await page.getByText('ready to assign').waitFor();
  await unfold(page, 'New envelope');
  await page.getByLabel('Name').fill(name);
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
  await page.getByRole('link', { name: 'Activity', exact: true }).click();
  await page.getByRole('link', { name: 'Add an entry' }).click();
  await page.getByLabel('Amount', { exact: true }).fill(amount);
  await page.getByLabel('Envelope').selectOption(envelope);
  await page.getByLabel('Description').fill(description);
  await page.getByRole('button', { name: 'Save' }).click();
  await page.getByText('Saved.').waitFor();
}
