import { Back } from './Back';
import { ActionForm } from './ActionForm';
import { send, type PutAway } from './api';
import { Load } from './Load';

export function PutAwayPage() {
  return (
    <main>
      <title>Archived and closed · Budget Ledger</title>
      <Back />
      <h1>Archived and closed</h1>
      <Load<PutAway> path="put-away">
        {({ accounts, envelopes }) =>
          accounts.length + envelopes.length === 0 ? (
            <p>
              Nothing is put away. Envelopes that you archive and accounts that
              you close are kept here.
            </p>
          ) : (
            <>
              <Items
                title="Envelopes"
                items={envelopes}
                bringBack={(id) => send(`envelopes/${id}/restore`)}
              />
              <Items
                title="Accounts"
                items={accounts}
                bringBack={(id) => send(`accounts/${id}/reopen`)}
              />
            </>
          )
        }
      </Load>
    </main>
  );
}

function Items({
  title,
  items,
  bringBack,
}: {
  title: string;
  items: PutAway['accounts'];
  bringBack: (id: string) => Promise<void>;
}) {
  return (
    items.length > 0 && (
      <section className="group">
        <h2>{title}</h2>
        {items.map(({ id, name }) => (
          <div key={id} className="card">
            <strong>{name}</strong>
            <ActionForm
              button={`Bring back ${name}`}
              action={() => bringBack(id)}
            />
          </div>
        ))}
      </section>
    )
  );
}
