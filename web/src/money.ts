import { Problem } from './api';

const tooLongForAChart = 100_000_00;

export function formatMoney(cents: number): string {
  return write(cents);
}

/** For charts, where cents are only clutter. */
export function formatDollars(cents: number): string {
  return write(
    cents,
    Math.abs(cents) < tooLongForAChart
      ? { maximumFractionDigits: 0 }
      : { notation: 'compact' },
  );
}

export function parseCents(text: string): number {
  // Commas only where thousands go, so that "12,50" is never read as $1,250.
  const dollarsAndCents = /^-?\$?(\d{1,3}(,\d{3})+|\d{1,10})?(\.\d{1,2})?$/;
  const typed = text.trim();
  const digits = typed.replace(/[$,]/g, '');

  if (!dollarsAndCents.test(typed) || !/\d/.test(digits)) {
    throw new Problem('Enter an amount such as 12.50.');
  }

  return Math.round(Number(digits) * 100);
}

/** Reads what was typed in BalanceFields. */
export function parseBalance(amount: string, owes: string): number {
  const cents = parseCents(amount);

  return owes === 'yes' ? -Math.abs(cents) : cents;
}

function write(cents: number, style?: Intl.NumberFormatOptions): string {
  return (cents / 100).toLocaleString('en-AU', {
    style: 'currency',
    currency: 'AUD',
    ...style,
  });
}
