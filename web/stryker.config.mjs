// Frontend mutation testing. Frozen with the other quality gates after Milestone 0.
import { globSync, statSync } from 'node:fs';

// This is by far the slowest check, so CI shares the files out between machines: "0/5" is the first of five parts.
// Every part has to reach 80% by itself. Without a part, all files are mutated.
const [part, parts] = (process.env.WEB_MUTATION_PART ?? '0/1')
  .split('/')
  .map(Number);
// Dealt out from the largest file to the smallest, so that the parts take about as long as each other.
const files = globSync('src/**/*.{ts,tsx}', {
  exclude: ['src/**/*.test.{ts,tsx}', 'src/test-setup.ts', 'src/main.tsx'],
})
  .sort()
  .sort((a, b) => statSync(b).size - statSync(a).size);
const otherParts = files.filter((_, index) => index % parts !== part);
// The patterns below would read a name like "[id].tsx" as other files, and leave those out of every part.
const oddName = files.find((file) => !/^[\w./-]+$/.test(file));
if (oddName)
  throw new Error(`Use only letters, digits, "-", "_" and "." in ${oddName}.`);
// Stryker passes when it has nothing to mutate.
if (otherParts.length === files.length)
  throw new Error('WEB_MUTATION_PART leaves no files to mutate.');

export default {
  testRunner: 'vitest',
  mutate: [
    'src/**/*.{ts,tsx}',
    '!src/**/*.test.{ts,tsx}',
    '!src/test-setup.ts',
    '!src/main.tsx',
    ...otherParts.map((file) => `!${file}`),
  ],
  reporters: ['progress', 'clear-text', 'html'],
  htmlReporter: { fileName: 'reports/mutation/index.html' },
  thresholds: { high: 90, low: 80, break: 80 },
};
