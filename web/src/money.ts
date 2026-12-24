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
  const cents = centsIn(text);

  if (cents === null) {
    throw new Problem('Enter an amount such as 12.50.');
  }

  return cents;
}

/** What somebody typed in cents, or null when it isn't an amount. */
export function centsIn(text: string): number | null {
  // Commas only where thousands go, so that "12,50" is never read as $1,250.
  const dollarsAndCents = /^-?\$?(\d{1,3}(,\d{3})+|\d{1,10})?(\.\d{1,2})?$/;
  const typed = text.trim();
  const digits = typed.replace(/[$,]/g, '');

  return dollarsAndCents.test(typed) && /\d/.test(digits)
    ? Math.round(Number(digits) * 100)
    : null;
}

/** Reads what was typed in BalanceFields. */
export function parseBalance(amount: string, owes: string): number {
  const cents = parseCents(amount);

  return owes === 'yes' ? -Math.abs(cents) : cents;
}

/**
 * How long it takes to pay back what is owed, with interest added every month before the payment.
 * Null when it takes more than 50 years, or never ends because the interest is more than the payment.
 */
export function payOff(
  owed: number,
  eachMonth: number,
  yearlyPercent: number,
): { months: number; interest: number } | null {
  const mostMonths = 600;
  let left = owed;
  let interest = 0;

  for (let months = 1; months <= mostMonths; months++) {
    const added = Math.round((left * yearlyPercent) / 100 / 12);
    interest += added;
    left += added - eachMonth;

    if (left <= 0) {
      return { months, interest };
    }
  }

  return null;
}

function write(cents: number, style?: Intl.NumberFormatOptions): string {
  return (cents / 100).toLocaleString('en-AU', {
    style: 'currency',
    currency: 'AUD',
    ...style,
  });
}
