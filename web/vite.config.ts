import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

const apiUrl = 'http://localhost:5080';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: { '/api': apiUrl, '/health': apiUrl },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    // A test that finishes without running an assertion fails.
    expect: { requireAssertions: true },
    setupFiles: ['./src/test-setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
  },
});
