import { ActionForm } from './ActionForm';
import { frequencies, send, type Bill } from './api';
import { BillForm } from './BillForm';
import { dayName, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';
import { goTo } from './route';

interface Props {
  id: string;
  /** Which date to pay, so that the page never moves on to the next one by itself. */
  due: string;
}

export function BillPage({ id, due }: Props) {
  return (
    <main>
      <a href="#/bills">‹ Bills and pay</a>
      <Load<Bill[]> path="bills">
        {(bills) => {
          const bill = bills.find((each) => each.id === id && each.due === due);

          return bill ? (
            // Starts again when newer values arrive, so that the form never mixes them with old ones.
            <Details key={JSON.stringify(bill)} bill={bill} />
          ) : (
            <p>
              This one was already paid, skipped, changed or stopped. Your bills
              show what is due next.
            </p>
          );
        }}
      </Load>
    </main>
  );
}

function Details({ bill }: { bill: Bill }) {
  const comesIn = bill.envelopeId === null;

  return (
    <>
      <title>{`${bill.name} · Budget Ledger`}</title>
      <h1>{bill.name}</h1>
      <p className="muted">
        {frequencies[bill.every]},{' '}
        {comesIn ? 'into' : `from the ${String(bill.envelope)} envelope and`}{' '}
        the {bill.account} account
      </p>
      <section className="card">
        <h2>Due {dayName(bill.due)}</h2>
        <ActionForm
          button={comesIn ? 'It came in' : 'I paid it'}
          action={async (read) => {
            await send(`bills/${bill.id}/pay`, {
              due: bill.due,
              amount: parseCents(read('amount')),
              paidOn: read('date'),
            });
            goTo('bills');
          }}
        >
          <MoneyField
            label={comesIn ? 'Amount that came in' : 'Amount paid'}
            defaultValue={(bill.amount / 100).toFixed(2)}
          />
          <Field
            label={comesIn ? 'Date it came in' : 'Date paid'}
            name="date"
            type="date"
            defaultValue={bill.due < today() ? bill.due : today()}
            max={today()}
          />
        </ActionForm>
        <p className="muted">
          This adds it to your entries. If your bank file already added it, skip
          this one instead.
        </p>
      </section>
      <details>
        <summary>Change it</summary>
        <BillForm
          button="Save"
          bill={bill}
          save={async (changed) => {
            await send(
              `bills/${bill.id}`,
              { due: bill.due, ...changed },
              'PUT',
            );
            goTo('bills');
          }}
        />
      </details>
      <details>
        <summary>Skip or stop</summary>
        <p>Skipping moves it to its next date and records nothing.</p>
        <ActionForm
          button="Skip this one"
          action={async () => {
            await send(`bills/${bill.id}/skip`, { due: bill.due });
            goTo('bills');
          }}
        />
        <p>
          Stopping removes it from this list. What you already recorded stays.
        </p>
        <ActionForm
          button="Stop it"
          action={async () => {
            await send(`bills/${bill.id}/stop`);
            goTo('bills');
          }}
        />
      </details>
    </>
  );
}
