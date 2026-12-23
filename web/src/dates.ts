const longMonth = new Intl.DateTimeFormat('en-AU', {
  timeZone: 'UTC',
  month: 'long',
  year: 'numeric',
});

const shortDay = new Intl.DateTimeFormat('en-AU', {
  timeZone: 'UTC',
  weekday: 'short',
  day: 'numeric',
  month: 'short',
});

/** Today as 2026-12-31. */
export function today(): string {
  return new Date().toISOString().slice(0, 10);
}

/** This month as 2026-12. */
export function thisMonth(): string {
  return today().slice(0, 7);
}

export function addMonths(month: string, count: number): string {
  const date = new Date(`${month}-01T00:00:00Z`);
  date.setUTCMonth(date.getUTCMonth() + count);

  return date.toISOString().slice(0, 7);
}

export function monthName(month: string): string {
  return longMonth.format(new Date(`${month}-01T00:00:00Z`));
}

export function dayName(date: string): string {
  return shortDay.format(new Date(`${date}T00:00:00Z`));
}
