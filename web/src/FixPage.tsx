import { Back } from './Back';
import type { Entry } from './api';
import { EntryForm } from './EntryForm';
import { Load } from './Load';

interface Props {
  id: string;
  month: string;
}

export function FixPage(entry: Props) {
  return (
    <main>
      <title>Fix an entry · Budget Ledger</title>
      <Back />
      <h1>Fix an entry</h1>
      <StartFrom {...entry} isFix />
    </main>
  );
}

export function AgainPage(entry: Props) {
  return (
    <main>
      <title>Add it again · Budget Ledger</title>
      <Back />
      <h1>Add it again</h1>
      <StartFrom {...entry} isFix={false} />
    </main>
  );
}

function StartFrom({ id, month, isFix }: Props & { isFix: boolean }) {
  return (
    <Load<Entry[]> path={`entries/${month}`}>
      {(entries) => {
        const entry = entries.find((each) => each.id === id);

        return entry ? (
          <EntryForm like={entry} isFix={isFix} />
        ) : (
          <p>This entry was already undone or replaced.</p>
        );
      }}
    </Load>
  );
}
