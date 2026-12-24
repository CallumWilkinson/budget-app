import type { Entry } from './api';
import { monthName } from './dates';
import { EntryList } from './EntryList';
import { Load } from './Load';
import { MonthHeading } from './MonthHeading';

export function ActivityPage({ month }: { month: string }) {
  return (
    <main>
      <title>{`Activity in ${monthName(month)} · Budget Ledger`}</title>
      <MonthHeading page="activity" month={month} />
      <Load<Entry[]> path={`entries/${month}`}>
        {(entries) =>
          entries.length === 0 ? (
            <p>Nothing recorded this month.</p>
          ) : (
            <EntryList entries={entries} />
          )
        }
      </Load>
      <p>
        <a href="#/find">Find an entry from any month</a>
      </p>
    </main>
  );
}
