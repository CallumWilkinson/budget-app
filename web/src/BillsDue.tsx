import type { AccountAhead, Bill, Envelope } from './api';
import { addDays, dayName, thisMonth, today } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

/**
 * Reminds the person of bills that are due soon or late, of envelopes that can't pay for this month's bills, and of
 * accounts that will run out in the next two months.
 */
export function BillsDue({ envelopes }: { envelopes: Envelope[] }) {
  return (
    <Load<Bill[]> path="bills">
      {(bills) => {
        const inAWeek = addDays(today(), 7);
        const soon = bills.filter((bill) => bill.due <= inAWeek);

        return (
          <>
            {soon.length > 0 && (
              <p>
                <a href="#/bills">
                  Due by {dayName(inAWeek)}:{' '}
                  {soon.map((bill) => bill.name).join(', ')}
                </a>
              </p>
            )}
            {envelopes.map((envelope) => (
              <Shortfall key={envelope.id} envelope={envelope} bills={bills} />
            ))}
            <Load<AccountAhead[]> path="bills/ahead">
              {(accounts) =>
                accounts.map((account) => (
                  <RunsOut key={account.id} account={account} />
                ))
              }
            </Load>
          </>
        );
      }}
    </Load>
  );
}

/** An account that owes money already, such as a credit card, has nothing to run out of. */
function RunsOut({ account }: { account: AccountAhead }) {
  const short = account.comingUp.find((each) => each.balance < 0);

  return (
    account.balance >= 0 &&
    short && (
      <p>
        <a href="#/ahead">
          {account.name} will be {formatMoney(-short.balance)} short on{' '}
          {dayName(short.date)}, after {short.name}
        </a>
      </p>
    )
  );
}

function Shortfall({ envelope, bills }: { envelope: Envelope; bills: Bill[] }) {
  const toPay = bills
    .filter((bill) => bill.envelopeId === envelope.id)
    .reduce((total, bill) => total + bill.leftThisMonth, 0);

  return (
    !envelope.isArchived &&
    toPay > Math.max(envelope.left, 0) && (
      <p>
        <a href={`#/envelope/${envelope.id}/${thisMonth()}`}>
          {envelope.name} needs {formatMoney(toPay - envelope.left)} more for
          this month’s bills
        </a>
      </p>
    )
  );
}
