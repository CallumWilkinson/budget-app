import type { Budget } from './api';
import { Back } from './Back';
import { thisMonth } from './dates';
import { isWindowsApp } from './edition';
import { Load } from './Load';
import { PrivacyPicture } from './PrivacyPicture';

const code = 'https://github.com/CallumWilkinson/budget-app';

export function PrivacyPage() {
  return (
    <main>
      <title>How your data stays private · Budget Ledger</title>
      <Back />
      <h1>How your data stays private</h1>
      {/* Waits for the budget, because the whole app has arrived by then and works with the internet off. */}
      <Load<Budget> path={`budget/${thisMonth()}`}>{() => <Proof />}</Load>
    </main>
  );
}

function Proof() {
  return (
    <>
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
          {isWindowsApp() ? (
            <li>
              Windows shows these pages with a part of Microsoft Edge, which{' '}
              <a href="https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/data-privacy">
                sends Microsoft some technical data
              </a>
              , such as whether it works well.
            </li>
          ) : (
            <li>
              GitHub hosts this page, and{' '}
              <a href="https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages">
                logs the internet address of everyone who opens it
              </a>
              . It never gets your transactions.
            </li>
          )}
          <li>
            Your budget is only on this device, so nobody can get it back for
            you. <a href="#/backup">Keep a copy</a>.
          </li>
        </ul>
      </details>
    </>
  );
}
