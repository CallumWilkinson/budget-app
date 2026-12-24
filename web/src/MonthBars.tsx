import type { MonthSpending } from './api';
import { shortMonthName } from './dates';
import { formatDollars } from './money';

interface Props {
  /** The page that each month links to, such as 'spending' or 'envelope/e1'. */
  page: string;
  months: MonthSpending[];
}

/** What was spent in each month, with the last one standing out. */
export function MonthBars({ page, months }: Props) {
  const most = Math.max(...months.map(({ spent }) => spent), 1);

  return (
    <section className="card">
      <h2>Spent each month</h2>
      <ol className="bars">
        {months.map(({ month, spent }, index) => (
          <li key={month}>
            <a
              href={`#/${page}/${month.slice(0, 7)}`}
              aria-current={index === months.length - 1 ? 'page' : undefined}
            >
              <div>
                <small>{formatDollars(spent)}</small>
                <div
                  style={{
                    height: `calc(${String(Math.max(spent / most, 0))} * (100% - 1.5rem))`,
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
