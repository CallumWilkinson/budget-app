import type { SpendingReport } from './api';
import { addMonths, monthName } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';
import { MonthBars } from './MonthBars';
import { MonthHeading } from './MonthHeading';

export function SpendingPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Spending in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="spending" month={month} />
      <Load<SpendingReport> path={`spending/${month}`}>
        {({ income, spent, months, balances, envelopes }) => (
          <>
            <Kept income={income} spent={spent} />
            <MonthBars
              title="Spent each month"
              page="spending"
              months={months}
            />
            {envelopes.length === 0 ? (
              <p>Nothing was spent this month or the one before.</p>
            ) : (
              <EnvelopeBars
                month={month}
                before={`in ${monthName(addMonths(month, -1))}`}
                envelopes={envelopes}
              />
            )}
            <MonthBars
              title="In all accounts after each month"
              page="spending"
              months={balances}
            />
          </>
        )}
      </Load>
      <p>
        <a href={`#/year/${month}`}>See a whole year</a>
      </p>
    </main>
  );
}

export function Kept({ income, spent }: { income: number; spent: number }) {
  return (
    <dl className="card">
      <dt>Came in</dt>
      <dd>{formatMoney(income)}</dd>
      <dt>Went out</dt>
      <dd>{formatMoney(spent)}</dd>
      <dt>Kept</dt>
      <dd>{formatMoney(income - spent)}</dd>
    </dl>
  );
}

export function EnvelopeBars({
  month,
  before,
  envelopes,
}: {
  month: string;
  /** When the amounts to compare with were spent, such as "in May 2026". */
  before: string;
  envelopes: SpendingReport['envelopes'];
}) {
  const most = Math.max(...envelopes.map(({ spent }) => spent), 1);

  return (
    <ul className="rows">
      {envelopes.map(({ id, name, spent, spentBefore }) => (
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
              {formatMoney(spentBefore)} {before}
            </small>
          </a>
        </li>
      ))}
    </ul>
  );
}
