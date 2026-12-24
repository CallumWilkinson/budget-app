import { ActionForm } from './ActionForm';
import { send, type Entry } from './api';
import { dayName, monthName } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';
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
            <ul className="rows">
              {entries.map((entry) => (
                <li key={entry.id}>
                  <EntryRow entry={entry} />
                </li>
              ))}
            </ul>
          )
        }
      </Load>
    </main>
  );
}

function EntryRow({ entry }: { entry: Entry }) {
  const amount = entry.kind === 'Spending' ? -entry.amount : entry.amount;
  const place = entry.toAccount
    ? `${entry.account} → ${entry.toAccount}`
    : [entry.envelope, entry.account].filter(Boolean).join(' · ');

  return (
    <details className="entry">
      <summary>
        <span>{entry.description || entry.kind}</span>
        <strong>{formatMoney(amount)}</strong>
        <small>
          {dayName(entry.date)} · {place}
        </small>
      </summary>
      <p>
        {entry.kind} of {formatMoney(entry.amount)}.
      </p>
      {entry.kind !== 'Correction' && (
        <p>
          <a
            className="button"
            href={`#/fix/${entry.date.slice(0, 7)}/${entry.id}`}
          >
            Fix this entry
          </a>
        </p>
      )}
      <ActionForm
        button="Undo this entry"
        action={() => send(`entries/${entry.id}/undo`)}
      />
    </details>
  );
}
