import { useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  send,
  type Account,
  type Budget,
  type Entry,
  type EntryKind,
  type Envelope,
} from './api';
import { Choice } from './Choice';
import { thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';
import { goTo } from './route';

interface Props {
  /** An entry to start from. */
  like?: Entry;
  /** Whether to replace that entry, because it was a mistake. */
  isFix?: boolean;
}

const kinds: EntryKind[] = ['Spending', 'Income', 'Refund', 'Transfer'];

export function EntryForm({ like, isFix }: Props) {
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
              <Fields
                accounts={accounts}
                budget={budget}
                like={like}
                isFix={isFix}
              />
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
  like,
  isFix,
}: Props & {
  accounts: Account[];
  budget: Budget;
}) {
  const [kind, setKind] = useState<EntryKind>(like?.kind ?? 'Spending');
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
            replaces: isFix ? like?.id : undefined,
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

          if (like) {
            goTo(`activity/${entry.date.slice(0, 7)}`);
          }
        }}
      >
        <MoneyField
          label="Amount"
          defaultValue={like && (like.amount / 100).toFixed(2)}
        />
        {usesEnvelope && (
          <EnvelopeChoice
            envelopes={budget.envelopes.filter((each) => !each.isArchived)}
            start={like?.envelopeId}
          />
        )}
        <Choice
          label={isTransfer ? 'From account' : 'Account'}
          name="account"
          prompt={like && 'Choose an account'}
          chosen={like?.accountId}
          options={accounts}
        />
        {isTransfer && (
          <Choice
            label="To account"
            name="to"
            prompt="Choose an account"
            chosen={like?.toAccountId}
            options={accounts}
          />
        )}
        <Field
          label="Date"
          name="date"
          type="date"
          defaultValue={isFix ? like?.date : today()}
          max={today()}
        />
        <Field
          label="Description (optional)"
          name="description"
          defaultValue={like?.description}
          maxLength={200}
          required={false}
          autoComplete="off"
        />
      </ActionForm>
    </>
  );
}

/** Says whether the chosen envelope can pay for it and, after saving, what is left then. */
function EnvelopeChoice({
  envelopes,
  start,
}: {
  envelopes: Envelope[];
  start?: string | null;
}) {
  const [id, setId] = useState(start);
  const chosen = envelopes.find((each) => each.id === id);

  return (
    <>
      <Choice
        label="Envelope"
        name="envelope"
        prompt="Choose an envelope"
        chosen={start}
        options={envelopes}
        onChoose={setId}
      />
      {chosen && (
        <p className="muted">
          {chosen.left < 0
            ? `${chosen.name} is overspent by ${formatMoney(-chosen.left)}`
            : `${chosen.name} has ${formatMoney(chosen.left)} left`}
        </p>
      )}
    </>
  );
}
