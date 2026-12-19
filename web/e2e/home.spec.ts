import { expect, test } from '@playwright/test';

test('Given the full stack is running, When the home page opens on a phone, Then it shows the API is connected', async ({
  page,
}) => {
  // Given
  const homePage = '/';

  // When
  await page.goto(homePage);

  // Then
  await expect(page.getByText('Budgeting in AUD')).toBeVisible();
});
