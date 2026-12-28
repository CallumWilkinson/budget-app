import { useEffect } from 'react';
import type { Budget } from './api';
import { thisMonth } from './dates';
import { Load } from './Load';
import { PrivacyPicture } from './PrivacyPicture';

const code = 'https://github.com/CallumWilkinson/budget-app';

/** Takes the place of the first page, or the back button would return to it and be sent on again. */
function ToSpending() {
  useEffect(() => {
    window.location.replace('#/spending');
  }, []);

  return null;
}

/** The first page for a new visitor. Somebody with their own money goes straight to it, unless they ask for this page. */
export function PrivacyPage({ isFirst }: { isFirst: boolean }) {
  return (
    <main>
      <title>Budget Ledger · Keep it to yourself</title>
      {/* Waits for the budget, because the whole app has arrived by then and works with the internet off. */}
      <Load<Budget> path={`budget/${thisMonth()}`}>
        {({ isExample }) =>
          isFirst && !isExample ? <ToSpending /> : <Story />
        }
      </Load>
    </main>
  );
}

function Story() {
  return (
    <>
      <h1>See where your money goes. Keep it to yourself.</h1>
      <p>
        Add a file from your bank and see what you spend it on. There is no
        account to make, and your transactions never leave your computer.
      </p>
      <a className="button" href="#/bank-file">
        Use my bank file
      </a>
      <a href="#/spending">Look around first</a>
      <PrivacyPicture />
      <h2>Check it yourself</h2>
      <p>
        <strong>Turn off your internet,</strong> then add your bank file. It
        still works, because the whole app is already here.
      </p>
      <p>
        <strong>Watch the counter</strong> at the bottom of every page. It
        counts the requests that this page makes, other than fetching the app
        itself.
      </p>
      <details>
        <summary>More ways to check, and the small print</summary>
        <ul className="checks">
          <li>
            The page tells your browser to refuse its requests to other sites.
            Links still open when you tap them.
          </li>
          <li>
            The app can’t be updated if{' '}
            <a href={`${code}/blob/main/web/e2e/browser/edition.spec.ts`}>
              a test
            </a>{' '}
            sees anything sent while a bank file is added.
          </li>
          <li>
            Anybody can <a href={code}>read the code</a>, or see{' '}
            <a href="#/how">how the app works</a>.
          </li>
          <li>
            GitHub hosts this page, and{' '}
            <a href="https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages">
              logs the internet address of everyone who opens it
            </a>
            . It never gets your transactions.
          </li>
          <li>
            Your budget is only in this browser, so nobody can get it back for
            you. <a href="#/backup">Keep a copy</a>.
          </li>
        </ul>
      </details>
      <a href="#/built">How it was built</a>
    </>
  );
}
