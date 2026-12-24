import { ActionForm } from './ActionForm';
import { send, type Account } from './api';
import { dayName, thisMonth } from './dates';
import { MonthEntries } from './EntryList';
import { BalanceFields, Field } from './Field';
import { Load } from './Load';
import { formatMoney, parseBalance } from './money';
import { goTo } from './route';

export function AccountPage({ id }: { id: string }) {
  return (
    <main>
      <a href="#/accounts">‹ Accounts</a>
      <Load<Account[]> path="accounts">
        {(accounts) => {
          const account = accounts.find((each) => each.id === id);

          return account ? (
            <Details account={account} />
          ) : (
            <p>This account is closed.</p>
          );
        }}
      </Load>
    </main>
  );
}

function Details({ account }: { account: Account }) {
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
      <h2>This month</h2>
      <MonthEntries
        month={thisMonth()}
        only={({ accountId, toAccountId }) =>
          [accountId, toAccountId].includes(account.id)
        }
      />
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
