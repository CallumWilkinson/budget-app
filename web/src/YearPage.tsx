import type { YearReport } from './api';
import { addMonths, monthName, thisMonth } from './dates';
import { Load } from './Load';
import { MonthHeading } from './MonthHeading';
import { EnvelopeBars, Kept } from './SpendingPage';

/** The twelve months that end with a month. */
export function YearPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Year to ${monthName(month)} · Budget Ledger`}</title>
      <a href={`#/spending/${month}`}>‹ One month</a>
      <MonthHeading page="year" month={month} step={12} />
      <p>
        The year from the start of {monthName(addMonths(month, -11))} to the end
        of {monthName(month)}.
      </p>
      <Load<YearReport> path={`years/${month}`}>
        {({ income, spent, envelopes }) => (
          <>
            <Kept income={income} spent={spent} />
            {envelopes.length === 0 ? (
              <p>Nothing was spent this year or the one before.</p>
            ) : (
              <EnvelopeBars
                month={month}
                before="the year before"
                envelopes={envelopes}
              />
            )}
          </>
        )}
      </Load>
      <p>
        <a href={`#/year/${lastFinancialYear()}`}>Last financial year</a>
      </p>
    </main>
  );
}

/** The last month of the newest Australian financial year that is over, which is always a June. */
function lastFinancialYear(): string {
  const month = thisMonth();
  const june = `${month.slice(0, 4)}-06`;

  return month > june ? june : addMonths(june, -12);
}
