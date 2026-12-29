import { useEffect } from 'react';
import type { Budget } from './api';
import { Back } from './Back';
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
      {!isFirst && <Back />}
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
      <a className="button" href="#/spending">
        Go to the app
      </a>
      <a className="button quiet" href="#/how">
        How it works
      </a>
      <a className="button quiet" href="#/built">
        How it was built
      </a>
      <h2>Why I built this</h2>
      <p>
        There are plenty of budgeting apps, and many want you to link your bank
        account. I never felt comfortable giving a company I don’t know a view
        of everything I spend.
      </p>
      <p>
        So I built one that doesn’t ask. You download a file from your bank,
        open it here, and see where your money went. Your transactions never
        leave your computer, there’s no account to make, and after your first
        visit it works with the internet unplugged.
      </p>
      <p>It’s free and open source, so anyone can check how it works.</p>
      <PrivacyPicture />
      <h2>Check it yourself</h2>
      <p>
        <strong>Turn off your internet,</strong> then{' '}
        <a href="#/bank-file">add your bank file</a>. It still works, because
        the whole app is already here.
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
    </>
  );
}
