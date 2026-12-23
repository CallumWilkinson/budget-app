import { ActionForm } from './ActionForm';
import { frequencies, type Account, type Bill, type Budget } from './api';
import { Choice } from './Choice';
import { thisMonth } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';

interface Props {
  button: string;
  /** The bill to start from. */
  bill?: Bill;
  save: (bill: object) => Promise<void>;
}

/** What a bill is, for a new one or to change one. */
export function BillForm({ button, bill, save }: Props) {
  return (
    <Load<Account[]> path="accounts">
      {(accounts) => (
        <Load<Budget> path={`budget/${thisMonth()}`}>
          {(budget) => (
            <ActionForm
              button={button}
              action={(read) =>
                save({
                  name: read('name'),
                  amount: parseCents(read('amount')),
                  envelopeId: read('envelope'),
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
              <Choice
                label="Paid from envelope"
                name="envelope"
                prompt="Choose an envelope"
                chosen={bill?.envelopeId}
                options={budget.envelopes.filter((each) => !each.isArchived)}
              />
              <Choice
                label="Paid from account"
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
          )}
        </Load>
      )}
    </Load>
  );
}
