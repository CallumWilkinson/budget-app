import { Problem } from './api';

const australianDollars = new Intl.NumberFormat('en-AU', {
  style: 'currency',
  currency: 'AUD',
});

const wholeDollars = new Intl.NumberFormat('en-AU', {
  style: 'currency',
  currency: 'AUD',
  maximumFractionDigits: 0,
});

const thousandsOfDollars = new Intl.NumberFormat('en-AU', {
  style: 'currency',
  currency: 'AUD',
  notation: 'compact',
});

const tooLongForAChart = 100_000_00;

// Commas only where thousands go, so that "12,50" is never read as $1,250.
const dollarsAndCents = /^-?\$?(\d{1,3}(,\d{3})+|\d{1,10})?(\.\d{1,2})?$/;

export function formatMoney(cents: number): string {
  return australianDollars.format(cents / 100);
}

/** For charts, where cents are only clutter. */
export function formatDollars(cents: number): string {
  const format =
    Math.abs(cents) < tooLongForAChart ? wholeDollars : thousandsOfDollars;

  return format.format(cents / 100);
}

export function parseCents(text: string): number {
  const typed = text.trim();
  const digits = typed.replace(/[$,]/g, '');

  if (!dollarsAndCents.test(typed) || !/\d/.test(digits)) {
    throw new Problem('Enter an amount such as 12.50.');
  }

  return Math.round(Number(digits) * 100);
}
