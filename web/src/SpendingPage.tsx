import type { SpendingReport } from './api';
import { addMonths, monthName, shortMonthName } from './dates';
import { Load } from './Load';
import { formatDollars, formatMoney } from './money';
import { MonthHeading } from './MonthHeading';

export function SpendingPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Spending in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="spending" month={month} />
      <Load<SpendingReport> path={`spending/${month}`}>
        {({ income, spent, months, envelopes }) => (
          <>
            <dl className="card">
              <dt>Came in</dt>
              <dd>{formatMoney(income)}</dd>
              <dt>Went out</dt>
              <dd>{formatMoney(spent)}</dd>
              <dt>Kept</dt>
              <dd>{formatMoney(income - spent)}</dd>
            </dl>
            <MonthBars months={months} />
            {envelopes.length === 0 ? (
              <p>Nothing was spent this month or the one before.</p>
            ) : (
              <EnvelopeBars month={month} envelopes={envelopes} />
            )}
          </>
        )}
      </Load>
    </main>
  );
}

function MonthBars({ months }: { months: SpendingReport['months'] }) {
  const most = Math.max(...months.map(({ spent }) => spent), 1);

  return (
    <section className="card">
      <h2>Spent each month</h2>
      <ol className="bars">
        {months.map(({ month, spent }, index) => (
          <li key={month}>
            <a
              href={`#/spending/${month.slice(0, 7)}`}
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

function EnvelopeBars({
  month,
  envelopes,
}: {
  month: string;
  envelopes: SpendingReport['envelopes'];
}) {
  const most = Math.max(...envelopes.map(({ spent }) => spent), 1);

  return (
    <ul className="rows">
      {envelopes.map(({ id, name, spent, spentMonthBefore }) => (
        <li key={id}>
          <a className="row" href={`#/envelope/${id}/${month}`}>
            <span>{name}</span>
            <strong>{formatMoney(spent)}</strong>
            <progress
              aria-hidden="true"
              max={most}
              value={Math.max(spent, 0)}
            />
            <small>
              {formatMoney(spentMonthBefore)} in{' '}
              {monthName(addMonths(month, -1))}
            </small>
          </a>
        </li>
      ))}
    </ul>
  );
}
