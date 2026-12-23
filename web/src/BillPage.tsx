import { ActionForm } from './ActionForm';
import { frequencies, send, type Bill } from './api';
import { dayName, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { parseCents } from './money';
import { goTo } from './route';

export function BillPage({ id }: { id: string }) {
  return (
    <main>
      <a href="#/bills">‹ Bills</a>
      <Load<Bill[]> path="bills">
        {(bills) => {
          const bill = bills.find((each) => each.id === id);

          return bill ? (
            // A new date starts the forms again, so that they never keep an amount or a day from the last one.
            <Details key={bill.due} bill={bill} />
          ) : (
            <p>This bill was stopped.</p>
          );
        }}
      </Load>
    </main>
  );
}

function Details({ bill }: { bill: Bill }) {
  return (
    <>
      <title>{`${bill.name} · Budget Ledger`}</title>
      <h1>{bill.name}</h1>
      <p className="muted">
        {frequencies[bill.every]}, from the {bill.envelope} envelope and the{' '}
        {bill.account} account
      </p>
      <section className="card">
        <h2>Due {dayName(bill.due)}</h2>
        <ActionForm
          button="I paid it"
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
            label="Amount paid"
            defaultValue={(bill.amount / 100).toFixed(2)}
          />
          <Field
            label="Date paid"
            name="date"
            type="date"
            defaultValue={bill.due < today() ? bill.due : today()}
            max={today()}
          />
        </ActionForm>
        <p className="muted">
          This adds the payment to your entries. If your bank file already added
          it, skip this one instead.
        </p>
      </section>
      <details>
        <summary>Skip or stop</summary>
        <p>Skipping moves the bill to its next date and records no payment.</p>
        <ActionForm
          button="Skip this one"
          action={async () => {
            await send(`bills/${bill.id}/skip`, { due: bill.due });
            goTo('bills');
          }}
        />
        <p>Stopping removes the bill. The payments you made stay.</p>
        <ActionForm
          button="Stop this bill"
          action={async () => {
            await send(`bills/${bill.id}/stop`);
            goTo('bills');
          }}
        />
      </details>
    </>
  );
}
