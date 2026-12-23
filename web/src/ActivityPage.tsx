import { monthName } from './dates';
import { MonthEntries } from './EntryList';
import { MonthHeading } from './MonthHeading';

export function ActivityPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Activity in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="activity" month={month} />
      <MonthEntries month={month} />
      <p>
        <a href="#/find">Find an entry from any month</a>
      </p>
    </main>
  );
}
