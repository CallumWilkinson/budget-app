import type { ReactNode } from 'react';
import { ActionForm } from './ActionForm';
import { send, type Entry } from './api';
import { dayName } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

interface Props {
  month: string;
  /** Which entries to show, when not all of them. */
  only?: (entry: Entry) => boolean;
  /** What to say about them all, above them. */
  about?: (entries: Entry[]) => ReactNode;
}

export function MonthEntries({ month, only = () => true, about }: Props) {
  return (
    <Load<Entry[]> path={`entries/${month}`}>
      {(all) => {
        const entries = all.filter(only);

        return entries.length === 0 ? (
          <p>Nothing recorded this month.</p>
        ) : (
          <>
            {about?.(entries)}
            <EntryList entries={entries} />
          </>
        );
      }}
    </Load>
  );
}

/** Entries that open to show more, with a way to fix or undo each. */
export function EntryList({ entries }: { entries: Entry[] }) {
  return (
    <ul className="rows">
      {entries.map((entry) => (
        <li key={entry.id}>
          <EntryRow entry={entry} />
        </li>
      ))}
    </ul>
  );
}

function EntryRow({ entry }: { entry: Entry }) {
  const amount = entry.kind === 'Spending' ? -entry.amount : entry.amount;
  const address = `${entry.date.slice(0, 7)}/${entry.id}`;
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
        <>
          <p>
            <a className="button" href={`#/fix/${address}`}>
              Fix this entry
            </a>
          </p>
          <p>
            <a href={`#/again/${address}`}>Add it again with another date</a>
          </p>
        </>
      )}
      <ActionForm
        button="Undo this entry"
        action={() => send(`entries/${entry.id}/undo`)}
      />
    </details>
  );
}
