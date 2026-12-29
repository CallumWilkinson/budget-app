import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { ask } from './api';
import { Field } from './Field';
import { Load } from './Load';

export function SharePage() {
  const [link, setLink] = useState<string>();

  return (
    <main>
      <title>Share this budget · Budget Ledger</title>
      <Back />
      <h1>Share this budget</h1>
      <Load<string[]> path="household/people">
        {(people) => (
          <ul className="rows">
            {people.map((email) => (
              <li key={email} className="row">
                {email}
              </li>
            ))}
          </ul>
        )}
      </Load>
      <section className="card">
        <p>
          Invite somebody you live with. They will see and change everything you
          can. A link works for a week. As soon as somebody joins, every link
          you made stops working.
        </p>
        {link ? (
          <ActionForm
            key="copy"
            button="Copy the link"
            done="Copied. Send it to them."
            action={() => navigator.clipboard.writeText(link)}
          >
            <Field label="Invite link" readOnly defaultValue={link} />
          </ActionForm>
        ) : (
          <ActionForm
            key="make"
            button="Make an invite link"
            action={async () => {
              const { invite } = await ask<{ invite: string }>(
                'household/invite',
                {},
              );
              setLink(`${window.location.origin}/#/join/${invite}`);
            }}
          />
        )}
      </section>
    </main>
  );
}
