import { useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  send,
  type Account,
  type Budget,
  type Entry,
  type EntryKind,
} from './api';
import { Choice } from './Choice';
import { thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';
import { goTo } from './route';

interface Props {
  /** The entry to replace, when this fixes a mistake. */
  wrong?: Entry;
}

const kinds: EntryKind[] = ['Spending', 'Income', 'Refund', 'Transfer'];

export function EntryForm({ wrong }: Props) {
  return (
    <Load<Account[]> path="accounts">
      {(accounts) =>
        accounts.length === 0 ? (
          <a className="button" href="#/accounts">
            Add an account first
          </a>
        ) : (
          <Load<Budget> path={`budget/${thisMonth()}`}>
            {(budget) => (
              <Fields accounts={accounts} budget={budget} wrong={wrong} />
            )}
          </Load>
        )
      }
    </Load>
  );
}

function Fields({
  accounts,
  budget,
  wrong,
}: Props & {
  accounts: Account[];
  budget: Budget;
}) {
  const [kind, setKind] = useState<EntryKind>(wrong?.kind ?? 'Spending');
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
        action={async (read) => {
          const entry = {
            replaces: wrong?.id,
            amount: parseCents(read('amount')),
            date: read('date'),
            description: read('description'),
          };
          const accountId = read('account');

          await send(
            `entries/${kind.toLowerCase()}`,
            isTransfer
              ? { ...entry, fromAccountId: accountId, toAccountId: read('to') }
              : usesEnvelope
                ? { ...entry, accountId, envelopeId: read('envelope') }
                : { ...entry, accountId },
          );

          if (wrong) {
            goTo(`activity/${entry.date.slice(0, 7)}`);
          }
        }}
      >
        <MoneyField
          label="Amount"
          defaultValue={wrong && (wrong.amount / 100).toFixed(2)}
        />
        {usesEnvelope && (
          <Choice
            label="Envelope"
            name="envelope"
            prompt="Choose an envelope"
            chosen={wrong?.envelopeId}
            options={budget.envelopes.filter((each) => !each.isArchived)}
          />
        )}
        <Choice
          label={isTransfer ? 'From account' : 'Account'}
          name="account"
          chosen={wrong?.accountId}
          options={accounts}
        />
        {isTransfer && (
          <Choice
            label="To account"
            name="to"
            prompt="Choose an account"
            chosen={wrong?.toAccountId}
            options={accounts}
          />
        )}
        <Field
          label="Date"
          name="date"
          type="date"
          defaultValue={wrong?.date ?? today()}
          max={today()}
        />
        <Field
          label="Description (optional)"
          name="description"
          defaultValue={wrong?.description}
          maxLength={200}
          required={false}
          autoComplete="off"
        />
      </ActionForm>
    </>
  );
}
