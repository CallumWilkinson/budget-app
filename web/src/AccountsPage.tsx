import { ActionForm } from './ActionForm';
import { send, type Account } from './api';
import { today } from './dates';
import { BalanceFields, Field } from './Field';
import { FileLink } from './FileLink';
import { Load } from './Load';
import { formatMoney, parseBalance } from './money';

export function AccountsPage({
  onSignedOut,
}: {
  onSignedOut?: (() => void) | undefined;
}) {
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
      <div className="more">
        {onSignedOut && <a href="#/share">Share this budget</a>}
        <FileLink path="entries/export" name="budget.csv" download>
          Download all entries as a spreadsheet
        </FileLink>
        {!onSignedOut && <a href="#/backup">Back up or restore</a>}
        <a href="#/put-away">Archived and closed</a>
        <a href="#/how">How this app works</a>
        <a href="#/built">How it was built</a>
        {onSignedOut && <a href="#/password">Change password</a>}
      </div>
      {onSignedOut && (
        <ActionForm
          button="Sign out"
          action={async () => {
            await send('auth/logout');
            onSignedOut();
          }}
        />
      )}
    </main>
  );
}

function NewAccount() {
  return (
    <ActionForm
      button="Add account"
      action={(read) =>
        send('accounts', {
          name: read('name'),
          openingBalance: parseBalance(read('amount'), read('owes')),
          openedOn: read('date'),
        })
      }
    >
      <Field label="Name" name="name" maxLength={100} autoComplete="off" />
      <BalanceFields />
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
