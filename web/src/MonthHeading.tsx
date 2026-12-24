import { addMonths, monthName } from './dates';

interface Props {
  page: string;
  month: string;
  /** The size of the heading, for a page that already has a title. */
  as?: 'h1' | 'h2';
  /** How many months each arrow goes. */
  step?: number;
}

export function MonthHeading({
  page,
  month,
  as: Heading = 'h1',
  step = 1,
}: Props) {
  const [before, after] = [addMonths(month, -step), addMonths(month, step)];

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
