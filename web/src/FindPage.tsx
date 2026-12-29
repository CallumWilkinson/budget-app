import { Back } from './Back';
import { ActionForm } from './ActionForm';
import type { Entry } from './api';
import { EntryList } from './EntryList';
import { Field } from './Field';
import { Load } from './Load';
import { formatMoney } from './money';
import { goTo } from './route';
import { spentOn } from './usual';

/** The server sends this many at most. */
const most = 100;

export function FindPage({ text }: { text: string }) {
  return (
    <main>
      <title>Find an entry · Budget Ledger</title>
      <Back />
      <h1>Find an entry</h1>
      <ActionForm
        button="Find"
        action={(read) => {
          goTo(`find/${encodeURIComponent(read('text'))}`);

          return Promise.resolve();
        }}
      >
        <Field
          key={text}
          label="A description, envelope, account or amount"
          name="text"
          type="search"
          defaultValue={text}
          maxLength={200}
        />
      </ActionForm>
      {text && (
        <Load<Entry[]> path={`entries/find?text=${encodeURIComponent(text)}`}>
          {(entries) =>
            entries.length === 0 ? (
              <p>Nothing has “{text}” in it.</p>
            ) : (
              <>
                {entries.length === most && <p>Only the newest {most} show.</p>}
                <Spent entries={entries} />
                <EntryList entries={entries} />
              </>
            )
          }
        </Load>
      )}
    </main>
  );
}

function Spent({ entries }: { entries: Entry[] }) {
  const spent = spentOn(entries);

  return spent > 0 && <p>You spent {formatMoney(spent)} on these.</p>;
}
