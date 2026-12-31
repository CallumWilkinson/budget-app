import { defineConfig, devices } from '@playwright/test';

const phone = {
  ...devices['Pixel 7'],
  launchOptions: {
    // Optional: use a preinstalled Chromium instead of `npx playwright install`.
    executablePath: process.env['PLAYWRIGHT_CHROMIUM_EXECUTABLE'],
  },
};

const browserEdition = 'http://localhost:4173';

// Everything runs at a phone viewport. The phone project needs the Docker Compose stack (see docker-compose.yml);
// the browser project needs only the files that scripts/build_browser.sh makes.
export default defineConfig({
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
      testDir: './e2e',
      testIgnore: ['browser/**', 'windows/**'],
      use: phone,
    },
    {
      name: 'browser',
      testDir: './e2e/browser',
      use: { ...phone, baseURL: browserEdition },
    },
    // Needs Windows, and what scripts/build_windows.sh makes. One window at a time can be open.
    ...(process.platform === 'win32'
      ? [
          {
            name: 'windows',
            testDir: './e2e/windows',
            workers: 1,
            use: { ...phone, baseURL: browserEdition, channel: 'msedge' },
          },
        ]
      : []),
  ],
  webServer: {
    command:
      'npx vite preview --outDir ../artifacts/browser --port 4173 --strictPort',
    url: browserEdition,
  },
});
