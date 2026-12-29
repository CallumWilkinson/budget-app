import { Back } from './Back';
import type { Change } from './api';
import { momentName } from './dates';
import { Load } from './Load';

/** The server sends this many at most. */
const most = 200;

export function ChangesPage() {
  return (
    <main>
      <title>What changed · Budget Ledger</title>
      <Back />
      <h1>What changed</h1>
      <p>
        Everything that anybody did here, newest first. Nothing is ever removed
        from this list.
      </p>
      <Load<Change[]> path="changes">
        {(changes) => <ChangeList changes={changes} />}
      </Load>
    </main>
  );
}

function ChangeList({ changes }: { changes: Change[] }) {
  const people = new Set(changes.map(({ by }) => by).filter(Boolean));

  return (
    <>
      {changes.length === most && <p>Only the newest {most} show.</p>}
      <ul className="rows">
        {changes.map(({ number, savedAt, text, by }) => (
          <li key={number} className="change">
            {text}
            <small>
              {momentName(savedAt)}
              {by && people.size > 1 && ` · ${by}`}
            </small>
          </li>
        ))}
      </ul>
    </>
  );
}
