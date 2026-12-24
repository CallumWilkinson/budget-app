import type { Envelope } from './api';

/** Every group in use, by name, with '' last for the envelopes that are in none. */
export function groupNames(envelopes: Envelope[]): string[] {
  const names = new Set(envelopes.map((each) => each.group));

  return [...names].sort((a, b) =>
    a && b ? a.localeCompare(b) : b.length - a.length,
  );
}
