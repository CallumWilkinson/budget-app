const melbourne = 'Australia/Melbourne';

/**
 * Today as 2026-12-31. The server decides what "today" is in Melbourne, so the app does too, wherever the phone is.
 */
export function today(): string {
  return dayIn(new Date());
}

/** This month as 2026-12. */
export function thisMonth(): string {
  return today().slice(0, 7);
}

export function addDays(date: string, count: number): string {
  const day = new Date(date);
  day.setUTCDate(day.getUTCDate() + count);

  return day.toISOString().slice(0, 10);
}

export function addMonths(month: string, count: number): string {
  const date = new Date(`${month}-01T00:00:00Z`);
  date.setUTCMonth(date.getUTCMonth() + count);

  return date.toISOString().slice(0, 7);
}

/** The last day of a month, such as 2026-12-31. */
export function lastDay(month: string): string {
  return addDays(`${addMonths(month, 1)}-01`, -1);
}

export function monthName(month: string): string {
  return write(`${month}-01`, { month: 'long', year: 'numeric' });
}

export function shortMonthName(month: string): string {
  return write(`${month}-01`, { month: 'short' });
}

/** A day such as Sat, 5 Dec, with the year when it isn't this one. */
export function dayName(date: string): string {
  return write(date, {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: date.slice(0, 4) === today().slice(0, 4) ? undefined : 'numeric',
  });
}

/** A moment as Melbourne's clocks showed it, such as Thu, 24 Dec, 7:48 am. */
export function momentName(moment: string): string {
  const time = new Date(moment).toLocaleTimeString('en-AU', {
    timeZone: melbourne,
    hour: 'numeric',
    minute: '2-digit',
  });

  return `${dayName(dayIn(moment))}, ${time}`;
}

function dayIn(moment: string | Date): string {
  return new Date(moment).toLocaleDateString('en-CA', {
    timeZone: melbourne,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  });
}

function write(date: string, parts: Intl.DateTimeFormatOptions): string {
  return new Date(date).toLocaleDateString('en-AU', {
    timeZone: 'UTC',
    ...parts,
  });
}
