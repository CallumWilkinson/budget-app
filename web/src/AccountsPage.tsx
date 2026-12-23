import { ActionForm } from './ActionForm';
import { send, type Account } from './api';
import { today } from './dates';
import { Field, MoneyField } from './Field';
import { Load } from './Load';
import { formatMoney, parseCents } from './money';

export function AccountsPage({ onSignedOut }: { onSignedOut: () => void }) {
  return (
    <main>
      <title>Accounts · Budget Ledger</title>
      <h1>Accounts</h1>
      <Load<Account[]> path="accounts">
        {(accounts) => (
          <>
            <section className="hero">
              <strong>
                {formatMoney(
                  accounts.reduce((total, each) => total + each.balance, 0),
                )}
              </strong>
              <span>in all accounts</span>
            </section>
            <ul className="rows">
              {accounts.map((account) => (
                <li key={account.id}>
                  <a className="row" href={`#/account/${account.id}`}>
                    <span>{account.name}</span>
                    <strong>{formatMoney(account.balance)}</strong>
                  </a>
                </li>
              ))}
            </ul>
            <details open={accounts.length === 0}>
              <summary>New account</summary>
              <NewAccount />
            </details>
          </>
        )}
      </Load>
      <ActionForm
        button="Sign out"
        action={async () => {
          await send('auth/logout');
          onSignedOut();
        }}
      />
    </main>
  );
}

function NewAccount() {
  return (
    <ActionForm
      button="Add account"
      action={(read) => {
        const amount = parseCents(read('amount'));

        return send('accounts', {
          name: read('name'),
          openingBalance: read('owes') === 'yes' ? -Math.abs(amount) : amount,
          openedOn: read('date'),
        });
      }}
    >
      <Field label="Name" name="name" maxLength={100} autoComplete="off" />
      <label>
        This account
        <select name="owes">
          <option value="no">holds money</option>
          <option value="yes">owes money, like a credit card</option>
        </select>
      </label>
      <MoneyField label="How much" />
      <Field
        label="As of"
        name="date"
        type="date"
        defaultValue={today()}
        max={today()}
      />
    </ActionForm>
  );
}
