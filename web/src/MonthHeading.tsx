import { addMonths, monthName } from './dates';

interface Props {
  page: string;
  month: string;
}

export function MonthHeading({ page, month }: Props) {
  const [before, after] = [addMonths(month, -1), addMonths(month, 1)];

  return (
    <header className="month">
      <a href={`#/${page}/${before}`} aria-label={monthName(before)}>
        ‹
      </a>
      <h1>{monthName(month)}</h1>
      <a href={`#/${page}/${after}`} aria-label={monthName(after)}>
        ›
      </a>
    </header>
  );
}
