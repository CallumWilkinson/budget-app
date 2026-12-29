import { Back } from './Back';
import { useState } from 'react';
import { ActionForm } from './ActionForm';
import { ask, Problem, type Account, type Budget } from './api';
import { Choice } from './Choice';
import { thisMonth } from './dates';
import { isBrowserEdition } from './edition';
import { Field } from './Field';
import { Load } from './Load';
import { goTo } from './route';

interface SortedFile {
  added: number;
  alreadyThere: number;
  /** Lines from before the account was opened or corrected. */
  tooEarly: number;
  lastDay: string;
}

/** From a bank's file to where the money went, with nothing to set up first. */
export function BankFilePage() {
  return (
    <main>
      <title>Add a bank file · Budget Ledger</title>
      <Back />
      <h1>Add a bank file</h1>
      <p>
        In your bank’s app or website, download your last three months of
        transactions as a CSV file, then choose it here. The app sorts them for
        you. Anything it already has isn’t counted twice.
      </p>
      {isBrowserEdition() && (
        <p>
          The file stays on this computer. It isn’t sent anywhere, and you can
          turn off your internet first.
        </p>
      )}
      <Load<Budget> path={`budget/${thisMonth()}`}>
        {({ isExample }) =>
          isExample ? (
            <>
              <p>
                Your own money takes the place of the example money, and of
                anything you added to it.
              </p>
              <FileForm accounts={[]} />
            </>
          ) : (
            <Load<Account[]> path="accounts">
              {(accounts) => <FileForm accounts={accounts} />}
            </Load>
          )
        }
      </Load>
    </main>
  );
}

function FileForm({ accounts }: { accounts: Account[] }) {
  const [file, setFile] = useState<File>();
  const [sorted, setSorted] = useState<SortedFile>();

  return (
    <>
      <ActionForm
        button="Show where my money went"
        action={async (read) => {
          setSorted(undefined);

          if (!file) {
            throw new Problem('Choose a file first.');
          }

          const result = await ask<SortedFile>('bank-file', {
            csv: await file.text(),
            moneyOutIsPlus: { minus: false, plus: true }[read('money-out')],
            accountId: read('account'),
          });

          if (result.added > 0 && result.tooEarly === 0) {
            goTo(`spending/${result.lastDay.slice(0, 7)}`);
          }

          setSorted(result);
          setFile(undefined);
        }}
      >
        <Field
          label="CSV file"
          type="file"
          accept=".csv,text/csv"
          required={false}
          onChange={(event) => {
            setFile(event.target.files?.[0]);
          }}
        />
        {accounts.length === 1 && (
          <p>
            This goes into {accounts[0]?.name}. If the file is for another
            account, <a href="#/accounts">add that account</a> first, as of the
            day its file starts.
          </p>
        )}
        {accounts.length > 1 && (
          <Choice
            label="Which account it is for"
            name="account"
            options={accounts}
            prompt="Choose an account"
          />
        )}
        <Choice
          label="How this file shows money out"
          name="money-out"
          options={[
            { id: 'unsure', name: 'I’m not sure' },
            { id: 'minus', name: 'With a minus, or in its own column' },
            { id: 'plus', name: 'Without a minus, like some cards' },
          ]}
        />
      </ActionForm>
      {sorted && <Outcome {...sorted} />}
    </>
  );
}

function Outcome({ added, alreadyThere, tooEarly, lastDay }: SortedFile) {
  return (
    <section className="card">
      <p role="status">
        {added === 0 ? 'Nothing was added.' : `Added ${lines(added)}.`}
        {alreadyThere > 0 && ` ${lines(alreadyThere)} already there.`}
        {tooEarly > 0 &&
          ` ${lines(tooEarly)} left out, from before an account was opened or matched with the bank.`}
      </p>
      <a className="button" href={`#/spending/${lastDay.slice(0, 7)}`}>
        See where the money went
      </a>
    </section>
  );
}

function lines(count: number): string {
  return count === 1 ? '1 line' : `${String(count)} lines`;
}
