import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { Problem, send, type Account, type Budget } from './api';
import { Choice } from './Choice';
import { thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';
import { goTo } from './route';

const mostParts = 20;

export function SplitPage() {
  return (
    <main>
      <title>Split a purchase · Budget Ledger</title>
      <Back />
      <h1>Split a purchase</h1>
      <Load<Account[]> path="accounts">
        {(accounts) => (
          <Load<Budget> path={`budget/${thisMonth()}`}>
            {(budget) =>
              accounts.length === 0 ? (
                <a className="button" href="#/accounts">
                  Add an account first
                </a>
              ) : (
                <Fields accounts={accounts} budget={budget} />
              )
            }
          </Load>
        )}
      </Load>
    </main>
  );
}

function Fields({ accounts, budget }: { accounts: Account[]; budget: Budget }) {
  // Besides the last envelope, which pays the rest.
  const [others, setOthers] = useState(1);
  const envelopes = budget.envelopes.filter((each) => !each.isArchived);

  return (
    <ActionForm
      button="Save"
      action={async (read) => {
        const date = read('date');
        const parts = Array.from({ length: others }, (_, index) => ({
          envelopeId: read(`envelope-${String(index)}`),
          amount: parseCents(read(`amount-${String(index)}`)),
        }));
        const rest = parts.reduce(
          (left, part) => left - part.amount,
          parseCents(read('amount')),
        );

        if (rest <= 0) {
          throw new Problem('Nothing is left for the last envelope to pay.');
        }

        await send('entries/split', {
          accountId: read('account'),
          date,
          description: read('description'),
          parts: [
            ...parts,
            { envelopeId: read('envelope-rest'), amount: rest },
          ],
        });
        goTo(`activity/${date.slice(0, 7)}`);
      }}
    >
      <MoneyField label="Total price" />
      {Array.from({ length: others }, (_, index) => (
        <fieldset key={index} className="card">
          <legend>Part {index + 1}</legend>
          <Choice
            label="Envelope"
            name={`envelope-${String(index)}`}
            prompt="Choose an envelope"
            options={envelopes}
          />
          <MoneyField label="Pays" name={`amount-${String(index)}`} />
        </fieldset>
      ))}
      {others < mostParts - 1 && (
        <button
          type="button"
          className="link"
          onClick={() => {
            setOthers(others + 1);
          }}
        >
          Add another part
        </button>
      )}
      {others > 1 && (
        <button
          type="button"
          className="link"
          onClick={() => {
            setOthers(others - 1);
          }}
        >
          Remove the last part
        </button>
      )}
      <Choice
        label="Envelope that pays the rest"
        name="envelope-rest"
        prompt="Choose an envelope"
        options={envelopes}
      />
      <Choice label="Account" name="account" options={accounts} />
      <Field
        label="Date"
        name="date"
        type="date"
        defaultValue={today()}
        max={today()}
      />
      <Field
        label="Description (optional)"
        name="description"
        maxLength={200}
        required={false}
        autoComplete="off"
      />
    </ActionForm>
  );
}
