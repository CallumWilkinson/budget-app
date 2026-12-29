import { useEffect } from 'react';
import type { Budget } from './api';
import { thisMonth } from './dates';
import { Load } from './Load';

/** The first page for a new visitor. Somebody with their own money goes straight to it. */
export function HomePage() {
  return (
    <main>
      <title>A truly private budgeting app · Budget Ledger</title>
      <Load<Budget> path={`budget/${thisMonth()}`}>
        {({ isExample }) => (isExample ? <Welcome /> : <ToSpending />)}
      </Load>
    </main>
  );
}

/** Takes the place of the first page, or the back button would return to it and be sent on again. */
function ToSpending() {
  useEffect(() => {
    window.location.replace('#/spending');
  }, []);

  return null;
}

function Welcome() {
  return (
    <>
      <h1>A truly private budgeting app</h1>
      <p>
        Upload a transaction history from your bank. Your data never leaves your
        device.
      </p>
      <a className="button big" href="#/spending">
        Go to the app
      </a>
      <a className="button quiet" href="#/why">
        Why I built this
      </a>
      <a className="button quiet" href="#/how">
        How it works
      </a>
      <a className="button quiet" href="#/built">
        AI workflow used to build this app
      </a>
    </>
  );
}
