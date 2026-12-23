import { frequencies, send, type Bill } from './api';
import { BillForm } from './BillForm';
import { dayName, lastDay, thisMonth, today } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

export function BillsPage() {
  return (
    <main>
      <title>Bills and pay · Budget Ledger</title>
      <a href="#/budget">‹ Budget</a>
      <h1>Bills and pay</h1>
      <Load<Bill[]> path="bills">
        {(bills) => (
          <>
            {bills.length === 0 && (
              <p>
                Add what you pay regularly, such as rent or the phone, and your
                pay. Your budget then reminds you a week before each one is due.
              </p>
            )}
            <LeftThisMonth
              what="Still to pay"
              bills={bills.filter((bill) => bill.envelopeId)}
            />
            <LeftThisMonth
              what="Still to come in"
              bills={bills.filter((bill) => !bill.envelopeId)}
            />
            <ul className="rows">
              {bills.map((bill) => (
                <li key={bill.id}>
                  <BillRow bill={bill} />
                </li>
              ))}
            </ul>
            {bills.length > 0 && <a href="#/ahead">See the next two months</a>}
            <details open={bills.length === 0}>
              <summary>New bill or pay</summary>
              <BillForm button="Add" save={(bill) => send('bills', bill)} />
            </details>
          </>
        )}
      </Load>
    </main>
  );
}

function LeftThisMonth({ what, bills }: { what: string; bills: Bill[] }) {
  const left = bills.reduce((total, bill) => total + bill.leftThisMonth, 0);

  return (
    left > 0 && (
      <p>
        {what} by {dayName(lastDay(thisMonth()))}:{' '}
        <strong>{formatMoney(left)}</strong>
      </p>
    )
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
      <small>
        {frequencies[bill.every]}
        {!bill.envelopeId && ', comes in'}
      </small>
      <small>
        {isLate ? 'Was due' : 'Due'} {dayName(bill.due)}
      </small>
    </a>
  );
}
