import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { send, type Account, type Budget, type EntryKind } from './api';
import { Choice } from './Choice';
import { thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';

const kinds: EntryKind[] = ['Spending', 'Income', 'Refund', 'Transfer'];

export function AddPage() {
  return (
    <main>
      <title>Add · Budget Ledger</title>
      <h1>Add</h1>
      <Load<Account[]> path="accounts">
        {(accounts) =>
          accounts.length === 0 ? (
            <a className="button" href="#/accounts">
              Add an account first
            </a>
          ) : (
            <Load<Budget> path={`budget/${thisMonth()}`}>
              {(budget) => <EntryForm accounts={accounts} budget={budget} />}
            </Load>
          )
        }
      </Load>
    </main>
  );
}

function EntryForm({
  accounts,
  budget,
}: {
  accounts: Account[];
  budget: Budget;
}) {
  const [kind, setKind] = useState<EntryKind>('Spending');
  const isTransfer = kind === 'Transfer';
  const usesEnvelope = kind === 'Spending' || kind === 'Refund';

  return (
    <>
      <fieldset className="kinds">
        <legend>What happened?</legend>
        {kinds.map((each) => (
          <label key={each}>
            <input
              type="radio"
              name="kind"
              checked={each === kind}
              onChange={() => {
                setKind(each);
              }}
            />
            {each}
          </label>
        ))}
      </fieldset>
      <ActionForm
        button="Save"
        done="Saved."
        action={(read) => {
          const entry = {
            amount: parseCents(read('amount')),
            date: read('date'),
            description: read('description'),
          };
          const accountId = read('account');

          return send(
            `entries/${kind.toLowerCase()}`,
            isTransfer
              ? { ...entry, fromAccountId: accountId, toAccountId: read('to') }
              : usesEnvelope
                ? { ...entry, accountId, envelopeId: read('envelope') }
                : { ...entry, accountId },
          );
        }}
      >
        <MoneyField label="Amount" />
        {usesEnvelope && (
          <Choice
            label="Envelope"
            name="envelope"
            prompt="Choose an envelope"
            options={budget.envelopes.filter((each) => !each.isArchived)}
          />
        )}
        <Choice
          label={isTransfer ? 'From account' : 'Account'}
          name="account"
          options={accounts}
        />
        {isTransfer && (
          <Choice
            label="To account"
            name="to"
            prompt="Choose an account"
            options={accounts}
          />
        )}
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
    </>
  );
}
