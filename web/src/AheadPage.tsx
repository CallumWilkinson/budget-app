import { Back } from './Back';
import type { AccountAhead } from './api';
import { dayName } from './dates';
import { Load } from './Load';
import { formatMoney } from './money';

export function AheadPage() {
  return (
    <main>
      <title>Coming up · Budget Ledger</title>
      <Back />
      <h1>Coming up</h1>
      <p>
        What your bills and pay do to each account in the next two months, if
        you spend nothing else.
      </p>
      <Load<AccountAhead[]> path="bills/ahead">
        {(accounts) =>
          accounts.length === 0 ? (
            <p>No bills or pay are due.</p>
          ) : (
            accounts.map((account) => (
              <Account key={account.id} account={account} />
            ))
          )
        }
      </Load>
    </main>
  );
}

function Account({ account }: { account: AccountAhead }) {
  const lowest = account.comingUp.reduce((least, each) =>
    each.balance < least.balance ? each : least,
  );

  return (
    <section className="group">
      <h2>
        <span>{account.name}</span> <span>{formatMoney(account.balance)}</span>
      </h2>
      <p>
        {lowest.balance < account.balance
          ? `The lowest it gets is ${formatMoney(lowest.balance)}, on ${dayName(lowest.date)}.`
          : 'It never gets lower than it is now.'}
      </p>
      <ul className="rows">
        {account.comingUp.map(({ date, name, change, balance }, index) => (
          <li key={index} className={balance < 0 ? 'row short' : 'row'}>
            <span>{name}</span>
            <strong>{formatMoney(change)}</strong>
            <small>{dayName(date)}</small>
            <small>leaves {formatMoney(balance)}</small>
          </li>
        ))}
      </ul>
    </section>
  );
}
