import { Back } from './Back';
import { ActionForm } from './ActionForm';
import {
  frequencies,
  send,
  type Bill,
  type Budget,
  type Envelope,
} from './api';
import { BillForm } from './BillForm';
import { kindOf } from './bills';
import { addMonths, dayName, monthName, thisMonth, today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';
import { goTo } from './route';

interface Props {
  id: string;
  /** Which date to pay, so that the page never moves on to the next one by itself. */
  due: string;
}

export function BillPage({ id, due }: Props) {
  return (
    <main>
      <Back />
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

const words = {
  Bill: { done: 'I paid it', amount: 'Amount paid', date: 'Date paid' },
  Income: {
    done: 'It came in',
    amount: 'Amount that came in',
    date: 'Date it came in',
  },
  Transfer: { done: 'I moved it', amount: 'Amount moved', date: 'Date moved' },
};

function Details({ bill }: { bill: Bill }) {
  const kind = kindOf(bill);

  return (
    <>
      <title>{`${bill.name} · Budget Ledger`}</title>
      <h1>{bill.name}</h1>
      <p className="muted">
        {frequencies[bill.every]},{' '}
        {kind === 'Bill' &&
          `from the ${String(bill.envelope)} envelope and the `}
        {kind === 'Income' && 'into the '}
        {kind === 'Transfer' && 'from the '}
        {bill.account} account
        {kind === 'Transfer' && ` to the ${String(bill.toAccount)} account`}
      </p>
      <section className="card">
        <h2>Due {dayName(bill.due)}</h2>
        <ActionForm
          button={words[kind].done}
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
            label={words[kind].amount}
            defaultValue={(bill.amount / 100).toFixed(2)}
          />
          <Field
            label={words[kind].date}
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
      <Load<Budget> path={`budget/${thisMonth()}`}>
        {({ envelopes }) => {
          const envelope = envelopes.find(
            ({ id, isArchived }) => id === bill.envelopeId && !isArchived,
          );

          return envelope && <SaveUp bill={bill} envelope={envelope} />;
        }}
      </Load>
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

/** Offers to spread a bill of a later month, such as car insurance, over the months until then. */
function SaveUp({ bill, envelope }: { bill: Bill; envelope: Envelope }) {
  const by = bill.due.slice(0, 7);
  const isFree =
    envelope.goal === 0 ||
    (envelope.goalBy ?? '9999').slice(0, 7) <= thisMonth();
  const missing = bill.amount - envelope.carriedOver;
  let months = 1;

  while (addMonths(thisMonth(), months - 1) < by) {
    months++;
  }

  return (
    months > 1 &&
    isFree &&
    missing > envelope.assigned && (
      <section className="card">
        <h2>Save up for it</h2>
        <p>
          With {formatMoney(Math.ceil(missing / months))} a month,{' '}
          {envelope.name} has it ready in {monthName(by)}.
        </p>
        <ActionForm
          button={`Make that ${envelope.name}’s goal`}
          action={async () => {
            await send(
              `envelopes/${envelope.id}/goal`,
              { goal: bill.amount, by: `${by}-01` },
              'PUT',
            );
            goTo(`envelope/${envelope.id}/${thisMonth()}`);
          }}
        />
      </section>
    )
  );
}
