// The server decides what "today" is in Melbourne, so the app does too, wherever the phone is.
const melbourneDate = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'Australia/Melbourne',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

const longMonth = new Intl.DateTimeFormat('en-AU', {
  timeZone: 'UTC',
  month: 'long',
  year: 'numeric',
});

const shortMonth = new Intl.DateTimeFormat('en-AU', {
  timeZone: 'UTC',
  month: 'short',
});

const shortDay = new Intl.DateTimeFormat('en-AU', {
  timeZone: 'UTC',
  weekday: 'short',
  day: 'numeric',
  month: 'short',
});

/** Today as 2026-12-31. */
export function today(): string {
  return melbourneDate.format(new Date());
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

export function shortMonthName(month: string): string {
  return shortMonth.format(new Date(`${month}-01T00:00:00Z`));
}

export function dayName(date: string): string {
  return shortDay.format(new Date(`${date}T00:00:00Z`));
}
