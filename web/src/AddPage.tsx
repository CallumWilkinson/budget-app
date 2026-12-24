import type { Entry } from './api';
import { addMonths, thisMonth } from './dates';
import { EntryForm } from './EntryForm';
import { Load } from './Load';

const mostShown = 6;

export function AddPage() {
  const month = thisMonth();

  return (
    <main>
      <title>Add · Budget Ledger</title>
      <h1>Add</h1>
      <Load<Entry[]> path={`entries/${month}`}>
        {(newest) => (
          <Load<Entry[]> path={`entries/${addMonths(month, -1)}`}>
            {(older) => <Recent entries={[...newest, ...older]} />}
          </Load>
        )}
      </Load>
      <EntryForm />
      <p>
        <a href="#/split">Split a purchase between envelopes</a>
      </p>
    </main>
  );
}

/** Leads to the form with the last entry of the same name already filled in. */
function Recent({ entries }: { entries: Entry[] }) {
  const named = entries.filter(
    (entry) => entry.description && entry.kind !== 'Correction',
  );
  const latest = named.filter(
    (entry, index) =>
      named.findIndex((each) => each.description === entry.description) ===
      index,
  );

  return (
    latest.length > 0 && (
      <section className="group">
        <h2>One you’ve had before?</h2>
        <ul className="recent">
          {latest.slice(0, mostShown).map((entry) => (
            <li key={entry.id}>
              <a href={`#/again/${entry.date.slice(0, 7)}/${entry.id}`}>
                {entry.description}
              </a>
            </li>
          ))}
        </ul>
      </section>
    )
  );
}
