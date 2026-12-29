import { Back } from './Back';
import { ActionForm } from './ActionForm';
import { send, type Account, type Entry } from './api';
import { dayName } from './dates';
import { MonthEntries } from './EntryList';
import { BalanceFields, Field } from './Field';
import { Load } from './Load';
import { formatMoney, parseBalance } from './money';
import { MonthHeading } from './MonthHeading';
import { PayOff } from './PayOff';
import { goTo } from './route';

export function AccountPage({ id, month }: { id: string; month: string }) {
  return (
    <main>
      <Back />
      <Load<Account[]> path="accounts">
        {(accounts) => {
          const account = accounts.find((each) => each.id === id);

          return account ? (
            <Details account={account} month={month} />
          ) : (
            <p>This account is closed.</p>
          );
        }}
      </Load>
    </main>
  );
}

function Details({ account, month }: { account: Account; month: string }) {
  return (
    <>
      <title>{`${account.name} · Budget Ledger`}</title>
      <h1>{account.name}</h1>
      <section className="hero">
        <strong>{formatMoney(account.balance)}</strong>
        <span>since {dayName(account.openedOn)}</span>
      </section>
      <a className="button" href={`#/import/${account.id}`}>
        Import from your bank
      </a>
      <MonthHeading page={`account/${account.id}`} month={month} as="h2" />
      <MonthEntries
        month={month}
        only={({ accountId, toAccountId }) =>
          [accountId, toAccountId].includes(account.id)
        }
        about={(entries) => <InAndOut id={account.id} entries={entries} />}
      />
      {account.balance < 0 && <PayOff owed={-account.balance} />}
      <section className="card">
        <h2>Doesn’t match your bank?</h2>
        <p>
          Type what the bank says. The difference is added to today’s activity,
          where you can undo it.
        </p>
        <ActionForm
          button="Match the bank"
          action={(read) =>
            send(
              `accounts/${account.id}/balance`,
              { balance: parseBalance(read('amount'), read('owes')) },
              'PUT',
            )
          }
        >
          <BalanceFields
            key={String(account.balance < 0)}
            owes={account.balance < 0}
          />
        </ActionForm>
      </section>
      <section className="card">
        <ActionForm
          button="Rename"
          action={(read) =>
            send(`accounts/${account.id}/name`, { name: read('name') }, 'PUT')
          }
        >
          <Field
            key={account.name}
            label="New name"
            name="name"
            maxLength={100}
            defaultValue={account.name}
          />
        </ActionForm>
      </section>
      <section className="card">
        <p>You can close an account when its balance is $0.</p>
        <ActionForm
          button="Close account"
          action={async () => {
            await send(`accounts/${account.id}/close`);
            goTo('accounts');
          }}
        />
      </section>
    </>
  );
}

function InAndOut({ id, entries }: { id: string; entries: Entry[] }) {
  const changes = entries.map((entry) => changeTo(id, entry));
  const cameIn = sum(changes.filter((change) => change > 0));
  const change = sum(changes);

  return (
    <p>
      {formatMoney(cameIn)} came in and {formatMoney(cameIn - change)} went out.
    </p>
  );
}

/** What an entry did to the balance of one of its accounts. */
function changeTo(id: string, { kind, amount, toAccountId }: Entry): number {
  const leaves =
    kind === 'Spending' || (kind === 'Transfer' && toAccountId !== id);

  return leaves ? -amount : amount;
}

function sum(amounts: number[]): number {
  return amounts.reduce((total, amount) => total + amount, 0);
}
