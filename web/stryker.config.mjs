// Frontend mutation testing. Frozen with the other quality gates after Milestone 0.
import { globSync, statSync } from 'node:fs';

// This is by far the slowest check, so CI shares the files out between machines: "0/8" is the first of eight parts.
// Every part has to reach 80% by itself. Without a part, all files are mutated.
const setting = process.env.WEB_MUTATION_PART ?? '0/1';
const [part, parts] = setting.split('/').map(Number);
if (!/^\d+\/\d+$/.test(setting) || part >= parts)
  throw new Error('WEB_MUTATION_PART must look like "0/8".');
// Nearly every test runs this file, so its mutants take as long as a whole part and get the first one to themselves.
const slowest = 'src/route.ts';
// The rest are dealt out from the largest file to the smallest, back and forth, so that the parts take about as long as
// each other.
const files = globSync('src/**/*.{ts,tsx}', {
  exclude: ['src/**/*.test.{ts,tsx}', 'src/test-setup.ts', 'src/main.tsx'],
})
  .sort()
  .sort((a, b) => statSync(b).size - statSync(a).size);
if (!files.includes(slowest))
  throw new Error(`${slowest} is gone, so name the slowest file here again.`);
const rest = files.filter((file) => file !== slowest);
const partOf = (file) => {
  if (parts === 1 || file === slowest) return 0;
  const round = Math.floor(rest.indexOf(file) / (parts - 1));
  const turn = rest.indexOf(file) % (parts - 1);
  return round % 2 === 0 ? 1 + turn : parts - 1 - turn;
};
const otherParts = files.filter((file) => partOf(file) !== part);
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
