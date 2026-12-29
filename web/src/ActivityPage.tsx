import { monthName } from './dates';
import { MonthEntries } from './EntryList';
import { MonthHeading } from './MonthHeading';

export function ActivityPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Activity in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="activity" month={month} />
      <a className="button" href="#/add">
        Add an entry
      </a>
      <a href="#/find">Find an entry from any month</a>
      <MonthEntries month={month} />
    </main>
  );
}
