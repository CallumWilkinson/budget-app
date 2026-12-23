import { frequencies, send, type Bill } from './api';
import { BillForm } from './BillForm';
import { addDays, addMonths, dayName, thisMonth, today } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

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
            <StillToPay bills={bills} />
            <ul className="rows">
              {bills.map((bill) => (
                <li key={bill.id}>
                  <BillRow bill={bill} />
                </li>
              ))}
            </ul>
            <details open={bills.length === 0}>
              <summary>New bill</summary>
              <BillForm
                button="Add bill"
                save={(bill) => send('bills', bill)}
              />
            </details>
          </>
        )}
      </Load>
    </main>
  );
}

function StillToPay({ bills }: { bills: Bill[] }) {
  const left = bills.reduce((total, bill) => total + bill.leftThisMonth, 0);
  const endOfMonth = addDays(`${addMonths(thisMonth(), 1)}-01`, -1);

  return (
    left > 0 && (
      <p>
        Still to pay by {dayName(endOfMonth)}:{' '}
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
      <small>{frequencies[bill.every]}</small>
      <small>
        {isLate ? 'Was due' : 'Due'} {dayName(bill.due)}
      </small>
    </a>
  );
}
