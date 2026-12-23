import type { Entry } from './api';
import { EntryForm } from './EntryForm';
import { Load } from './Load';

export function FixPage({ id, month }: { id: string; month: string }) {
  return (
    <main>
      <title>Fix an entry · Budget Ledger</title>
      <h1>Fix an entry</h1>
      <Load<Entry[]> path={`entries/${month}`}>
        {(entries) => {
          const entry = entries.find((each) => each.id === id);

          return entry ? (
            <EntryForm wrong={entry} />
          ) : (
            <p>This entry was already undone or replaced.</p>
          );
        }}
      </Load>
    </main>
  );
}
