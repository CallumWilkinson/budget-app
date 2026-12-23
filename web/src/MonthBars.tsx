import type { MonthTotal } from './api';
import { shortMonthName } from './dates';
import { formatDollars } from './money';

interface Props {
  title: string;
  /** The page that each month links to, such as 'spending' or 'envelope/e1'. */
  page: string;
  months: MonthTotal[];
}

/** An amount for each month, with the last one standing out. */
export function MonthBars({ title, page, months }: Props) {
  const most = Math.max(...months.map(({ total }) => total), 1);

  return (
    <section className="card">
      <h2>{title}</h2>
      <ol className="bars">
        {months.map(({ month, total }, index) => (
          <li key={month}>
            <a
              href={`#/${page}/${month.slice(0, 7)}`}
              aria-current={index === months.length - 1 ? 'page' : undefined}
            >
              <div>
                <small>{formatDollars(total)}</small>
                <div
                  style={{
                    height: `calc(${String(Math.max(total / most, 0))} * (100% - 1.5rem))`,
                  }}
                />
              </div>
              <span>{shortMonthName(month.slice(0, 7))}</span>
            </a>
          </li>
        ))}
      </ol>
    </section>
  );
}
