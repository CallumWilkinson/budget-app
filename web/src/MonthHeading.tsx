import { addMonths, monthName } from './dates';

interface Props {
  page: string;
  month: string;
  /** The size of the heading, for a page that already has a title. */
  as?: 'h1' | 'h2';
}

export function MonthHeading({ page, month, as: Heading = 'h1' }: Props) {
  const [before, after] = [addMonths(month, -1), addMonths(month, 1)];

  return (
    <header className="month">
      <a href={`#/${page}/${before}`} aria-label={monthName(before)}>
        ‹
      </a>
      <Heading>{monthName(month)}</Heading>
      <a href={`#/${page}/${after}`} aria-label={monthName(after)}>
        ›
      </a>
    </header>
  );
}
