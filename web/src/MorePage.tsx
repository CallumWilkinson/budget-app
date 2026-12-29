import { ActionForm } from './ActionForm';
import { send } from './api';
import { FileLink } from './FileLink';

/** Leads to everything that isn't needed every week, so that the other tabs stay simple. */
export function MorePage({
  onSignedOut,
}: {
  onSignedOut?: (() => void) | undefined;
}) {
  return (
    <main>
      <title>More · Budget Ledger</title>
      <h1>More</h1>
      <section className="group">
        <h2>Your money</h2>
        <ul className="rows menu">
          <Item to="accounts" name="Accounts">
            What each one holds, and matching it with your bank
          </Item>
          {onSignedOut ? (
            <Item to="share" name="Share this budget">
              With somebody you live with
            </Item>
          ) : (
            <Item to="backup" name="Back up or restore">
              Keep your own copy, or delete everything
            </Item>
          )}
        </ul>
      </section>
      <section className="group">
        <h2>Advanced</h2>
        <ul className="rows menu">
          <Item to="bills" name="Bills and pay">
            What is due, and payments that look regular
          </Item>
          <Item to="ahead" name="The next two months">
            How low each account will get
          </Item>
          <Item to="year" name="A whole year">
            Such as the last financial year
          </Item>
          <Item to="split" name="Split a purchase">
            One receipt, more than one envelope
          </Item>
          <Item to="check-file" name="Check a bank file line by line">
            For transfers between your own accounts
          </Item>
          <Item to="history" name="Look back to a day">
            The whole budget as it was
          </Item>
          <Item to="changes" name="Every change, step by step">
            Nothing is ever lost
          </Item>
          <Item to="put-away" name="Archived and closed">
            Bring back an envelope or account
          </Item>
          <li>
            <FileLink
              path="entries/export"
              name="budget.csv"
              className="row"
              download
            >
              <span>Download a spreadsheet</span>
              <small>Every entry, to use somewhere else</small>
            </FileLink>
          </li>
        </ul>
      </section>
      <section className="group">
        <h2>About this app</h2>
        <ul className="rows menu">
          {!onSignedOut && (
            <>
              <Item to="private" name="How your data stays private">
                And how to check it yourself
              </Item>
              <Item to="why" name="Why I built this">
                And why it doesn’t ask to link your bank
              </Item>
            </>
          )}
          <Item to="how" name="How it works">
            Try it on a small model
          </Item>
          <Item to="built" name="AI workflow used to build this app">
            And the checks that stop the AI’s mistakes
          </Item>
        </ul>
      </section>
      {onSignedOut && (
        <>
          <a href="#/password">Change password</a>
          <ActionForm
            button="Sign out"
            action={async () => {
              await send('auth/logout');
              onSignedOut();
            }}
          />
        </>
      )}
    </main>
  );
}

function Item({
  to,
  name,
  children,
}: {
  to: string;
  name: string;
  children: string;
}) {
  return (
    <li>
      <a className="row" href={`#/${to}`}>
        <span>{name}</span>
        <small>{children}</small>
      </a>
    </li>
  );
}
