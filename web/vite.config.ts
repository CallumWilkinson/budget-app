import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

const apiUrl = 'http://localhost:5080';

/** The browser edition has no server to send headers, so the page itself tells the browser what it may load. */
const policy = {
  tag: 'meta',
  injectTo: 'head-prepend',
  attrs: {
    'http-equiv': 'Content-Security-Policy',
    content:
      "default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; manifest-src 'self'; worker-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'",
  },
} as const;

export default defineConfig(({ mode }) => ({
  plugins: [
    react(),
    mode === 'browser' && {
      name: 'policy',
      transformIndexHtml: () => [policy],
    },
  ],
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
}));
