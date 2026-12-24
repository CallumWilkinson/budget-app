import { ActionForm } from './ActionForm';
import { frequencies, send, type Account, type Bill, type Budget } from './api';
import { Choice } from './Choice';
import { dayName, thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';

export function BillsPage() {
  return (
    <main>
      <title>Bills · Budget Ledger</title>
      <a href="#/budget">‹ Budget</a>
      <h1>Bills</h1>
      <Load<Bill[]> path="bills">
        {(bills) => (
          <>
            {bills.length === 0 && (
              <p>
                Add what you pay regularly, such as rent or the phone. Your
                budget then reminds you a week before each one is due.
              </p>
            )}
            <ul className="rows">
              {bills.map((bill) => (
                <li key={bill.id}>
                  <BillRow bill={bill} />
                </li>
              ))}
            </ul>
            <details open={bills.length === 0}>
              <summary>New bill</summary>
              <NewBill />
            </details>
          </>
        )}
      </Load>
    </main>
  );
}

function BillRow({ bill }: { bill: Bill }) {
  const isLate = bill.due < today();

  return (
    <a
      className={isLate ? 'row short' : 'row'}
      href={`#/bill/${bill.id}/${bill.due}`}
    >
      <span>{bill.name}</span>
      <strong>{formatMoney(bill.amount)}</strong>
      <small>{frequencies[bill.every]}</small>
      <small>
        {isLate ? 'Was due' : 'Due'} {dayName(bill.due)}
      </small>
    </a>
  );
}

function NewBill() {
  return (
    <Load<Account[]> path="accounts">
      {(accounts) => (
        <Load<Budget> path={`budget/${thisMonth()}`}>
          {(budget) => (
            <ActionForm
              button="Add bill"
              action={(read) =>
                send('bills', {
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
              />
              <MoneyField label="Amount, or your best guess" />
              <Choice
                label="Paid from envelope"
                name="envelope"
                prompt="Choose an envelope"
                options={budget.envelopes.filter((each) => !each.isArchived)}
              />
              <Choice
                label="Paid from account"
                name="account"
                prompt="Choose an account"
                options={accounts}
              />
              <Choice
                label="How often"
                name="every"
                chosen="Monthly"
                options={Object.entries(frequencies).map(([id, name]) => ({
                  id,
                  name,
                }))}
              />
              <Field label="Next due" name="date" type="date" />
            </ActionForm>
          )}
        </Load>
      )}
    </Load>
  );
}
