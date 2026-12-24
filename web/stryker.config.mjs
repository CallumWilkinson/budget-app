// Frontend mutation testing. Frozen with the other quality gates after Milestone 0.
import { globSync } from 'node:fs';

// This is by far the slowest check, so CI shares the files out between machines: "0/4" is the first of four parts.
// Every file is in exactly one part, and every part has to reach 80% by itself. Without a part, all files are mutated.
const [part, parts] = (process.env.WEB_MUTATION_PART ?? '0/1')
  .split('/')
  .map(Number);

const files = globSync('src/**/*.{ts,tsx}')
  .filter(
    (file) =>
      !/\.test\.tsx?$/.test(file) &&
      !['src/test-setup.ts', 'src/main.tsx'].includes(file),
  )
  .sort();

export default {
  testRunner: 'vitest',
  mutate: files.filter((_, index) => index % parts === part),
  reporters: ['progress', 'clear-text', 'html'],
  htmlReporter: { fileName: 'reports/mutation/index.html' },
  thresholds: { high: 90, low: 80, break: 80 },
};
