import { useId, useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  frequencies,
  type Account,
  type Budget,
  type RegularPayment,
} from './api';
import { Choice } from './Choice';
import { thisMonth } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';

interface Props {
  button: string;
  /** What to start from. */
  bill?: RegularPayment;
  save: (bill: object) => Promise<void>;
}

const kinds = [
  { comesIn: false, name: 'A bill' },
  { comesIn: true, name: 'Income' },
];

/** What a bill or regular income is, for a new one or to change one. */
export function BillForm({ button, bill, save }: Props) {
  // Several of these forms can be on one page, and radio buttons with one name work as one group.
  const kindName = useId();
  const [comesIn, setComesIn] = useState(bill?.envelopeId === null);

  return (
    <Load<Account[]> path="accounts">
      {(accounts) => (
        <Load<Budget> path={`budget/${thisMonth()}`}>
          {(budget) => (
            <>
              <fieldset className="kinds">
                <legend>What is it?</legend>
                {kinds.map((kind) => (
                  <label key={kind.name}>
                    <input
                      type="radio"
                      name={kindName}
                      checked={kind.comesIn === comesIn}
                      onChange={() => {
                        setComesIn(kind.comesIn);
                      }}
                    />
                    {kind.name}
                  </label>
                ))}
              </fieldset>
              <ActionForm
                button={button}
                action={(read) =>
                  save({
                    name: read('name'),
                    amount: parseCents(read('amount')),
                    envelopeId: comesIn ? null : read('envelope'),
                    accountId: read('account'),
                    every: read('every'),
                    firstDue: read('date'),
                  })
                }
              >
                <Field
                  label="Name"
                  name="name"
                  maxLength={100}
                  autoComplete="off"
                  defaultValue={bill?.name}
                />
                <MoneyField
                  label="Amount, or your best guess"
                  defaultValue={bill && (bill.amount / 100).toFixed(2)}
                />
                {!comesIn && (
                  <Choice
                    label="Paid from envelope"
                    name="envelope"
                    prompt="Choose an envelope"
                    chosen={bill?.envelopeId}
                    options={budget.envelopes.filter(
                      (each) => !each.isArchived,
                    )}
                  />
                )}
                <Choice
                  label={comesIn ? 'Paid into account' : 'Paid from account'}
                  name="account"
                  prompt="Choose an account"
                  chosen={bill?.accountId}
                  options={accounts}
                />
                <Choice
                  label="How often"
                  name="every"
                  chosen={bill?.every ?? 'Monthly'}
                  options={Object.entries(frequencies).map(([id, name]) => ({
                    id,
                    name,
                  }))}
                />
                <Field
                  label="Next due"
                  name="date"
                  type="date"
                  defaultValue={bill?.due}
                />
              </ActionForm>
            </>
          )}
        </Load>
      )}
    </Load>
  );
}
