import type { Entry, MonthTotal } from './api';
import { thisMonth } from './dates';

/** What a month costs on average, from the first one with spending to the last one that is over, or 0 before then. */
export function usualSpending(months: MonthTotal[]): number {
  const over = months.filter(({ month }) => month < thisMonth());
  const used = over.slice(over.findIndex(({ total }) => total > 0));

  return used.length === 0
    ? 0
    : Math.round(used.reduce((sum, { total }) => sum + total, 0) / used.length);
}

/** What the spending among some entries came to, after refunds. */
export function spentOn(entries: Entry[]): number {
  return entries.reduce(
    (total, { kind, amount }) =>
      total + (kind === 'Spending' ? amount : kind === 'Refund' ? -amount : 0),
    0,
  );
}
