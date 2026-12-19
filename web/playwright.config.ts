import { defineConfig, devices } from '@playwright/test';

// Runs against the Docker Compose stack (see docker-compose.yml) at a phone viewport.
export default defineConfig({
  testDir: './e2e',
  forbidOnly: true,
  retries: 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:8080',
    trace: 'retain-on-failure',
  },
  projects: [
    {
      name: 'phone',
      use: {
        ...devices['Pixel 7'],
        launchOptions: {
          // Optional: use a preinstalled Chromium instead of `npx playwright install`.
          executablePath: process.env['PLAYWRIGHT_CHROMIUM_EXECUTABLE'],
        },
      },
    },
  ],
});
