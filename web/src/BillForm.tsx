import { useId, useState } from 'react';
import { ActionForm } from './ActionForm';
import {
  frequencies,
  type Account,
  type Budget,
  type RegularPayment,
} from './api';
import { kindOf } from './bills';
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

const kinds = {
  Bill: { name: 'A bill', account: 'Paid from account' },
  Income: { name: 'Income', account: 'Paid into account' },
  Transfer: { name: 'A transfer', account: 'From account' },
};

/** What a bill, regular income or regular transfer is, for a new one or to change one. */
export function BillForm({ button, bill, save }: Props) {
  // Several of these forms can be on one page, and radio buttons with one name work as one group.
  const kindName = useId();
  const [kind, setKind] = useState(bill ? kindOf(bill) : 'Bill');
  // Kept apart, so that changing what it is never turns around where the money goes.
  const [from, setFrom] = useState(
    kind === 'Income' ? undefined : bill?.accountId,
  );
  const [into, setInto] = useState(
    kind === 'Income' ? bill?.accountId : bill?.toAccountId,
  );
  const account = {
    Bill: from ?? into,
    Income: into ?? from,
    Transfer: from,
  }[kind];

  return (
    <Load<Account[]> path="accounts">
      {(accounts) => (
        <Load<Budget> path={`budget/${thisMonth()}`}>
          {(budget) => (
            <>
              <fieldset className="kinds">
                <legend>What is it?</legend>
                {(['Bill', 'Income', 'Transfer'] as const).map((each) => (
                  <label key={each}>
                    <input
                      type="radio"
                      name={kindName}
                      checked={each === kind}
                      onChange={() => {
                        setKind(each);
                      }}
                    />
                    {kinds[each].name}
                  </label>
                ))}
              </fieldset>
              <ActionForm
                button={button}
                action={(read) =>
                  save({
                    name: read('name'),
                    amount: parseCents(read('amount')),
                    envelopeId: kind === 'Bill' ? read('envelope') : null,
                    toAccountId: kind === 'Transfer' ? read('to') : null,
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
                {kind === 'Bill' && (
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
                  key={kind}
                  label={kinds[kind].account}
                  name="account"
                  prompt="Choose an account"
                  chosen={account}
                  onChoose={kind === 'Income' ? setInto : setFrom}
                  options={accounts}
                />
                {kind === 'Transfer' && (
                  <Choice
                    label="To account"
                    name="to"
                    prompt="Choose an account"
                    chosen={into}
                    onChoose={setInto}
                    options={accounts}
                  />
                )}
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
