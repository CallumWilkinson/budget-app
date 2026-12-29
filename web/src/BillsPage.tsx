import { Back } from './Back';
import { useState } from 'react';
import { frequencies, send, type Bill, type RegularPayment } from './api';
import { BillForm } from './BillForm';
import { kindOf } from './bills';
import { dayName, lastDay, thisMonth, today } from './dates';
import { FileLink } from './FileLink';
import { Load } from './Load';
import { formatMoney } from './money';

export function BillsPage() {
  const [added, setAdded] = useState(0);

  return (
    <main>
      <title>Bills and pay · Budget Ledger</title>
      <Back />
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
              bills={bills.filter((bill) => kindOf(bill) === 'Bill')}
            />
            <LeftThisMonth
              what="Still to come in"
              bills={bills.filter((bill) => kindOf(bill) === 'Income')}
            />
            <OnAverage bills={bills} />
            <ul className="rows">
              {bills.map((bill) => (
                <li key={bill.id}>
                  <BillRow bill={bill} />
                </li>
              ))}
            </ul>
            {bills.length > 0 && (
              <div className="more">
                <a href="#/ahead">See the next two months</a>
                <FileLink path="bills/calendar.ics" name="bills.ics">
                  Add these to your phone’s calendar
                </FileLink>
              </div>
            )}
            <details open={bills.length === 0}>
              <summary>New bill, pay or transfer</summary>
              {/* A new form each time, so that nothing chosen for the last one stays. */}
              <BillForm
                key={added}
                button="Add"
                save={async (bill) => {
                  await send('bills', bill);
                  setAdded((count) => count + 1);
                }}
              />
            </details>
          </>
        )}
      </Load>
      <Load<RegularPayment[]> path="bills/regular">
        {(payments) =>
          payments.length > 0 && (
            <>
              <h2>These look regular</h2>
              <p>
                Each came three times in a row for the same amount. Tap one to
                check it and add it.
              </p>
              {payments.map((payment) => (
                <Suggestion key={JSON.stringify(payment)} payment={payment} />
              ))}
            </>
          )
        }
      </Load>
    </main>
  );
}

const timesAYear = {
  Weekly: 52,
  Fortnightly: 26,
  Monthly: 12,
  Quarterly: 4,
  Yearly: 1,
};

/** What the bills cost on average, however often each one comes, and how much of the regular income that is. */
function OnAverage({ bills }: { bills: Bill[] }) {
  const inAYear = (kind: string) =>
    bills
      .filter((bill) => kindOf(bill) === kind)
      .reduce((sum, { amount, every }) => sum + amount * timesAYear[every], 0);
  const cost = inAYear('Bill');
  const income = inAYear('Income');

  return (
    cost > 0 && (
      <p>
        Your bills come to about {formatMoney(Math.round(cost / 12))} a month,
        or {formatMoney(cost)} a year.
        {income > 0 &&
          ` That is ${String(Math.round((cost / income) * 100))}% of your regular income.`}
      </p>
    )
  );
}

function Suggestion({ payment }: { payment: RegularPayment }) {
  return (
    <details>
      <summary>
        {payment.name}, {formatMoney(payment.amount)},{' '}
        {frequencies[payment.every].toLowerCase()}
      </summary>
      <BillForm
        button={payment.envelopeId ? 'Add this bill' : 'Add this income'}
        bill={payment}
        save={(bill) => send('bills', bill)}
      />
    </details>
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
        {kindOf(bill) === 'Income' && ', comes in'}
        {kindOf(bill) === 'Transfer' && `, to ${String(bill.toAccount)}`}
      </small>
      <small>
        {isLate ? 'Was due' : 'Due'} {dayName(bill.due)}
      </small>
    </a>
  );
}
