import { useEffect } from 'react';
import type { Budget } from './api';
import { thisMonth } from './dates';
import { Load } from './Load';

/** The first page for a new visitor. Somebody with their own money goes straight to it. */
export function HomePage() {
  return (
    <main>
      <title>Budget Ledger · Keep it to yourself</title>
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
      <h1>See where your money goes. Keep it to yourself.</h1>
      <p>
        Add a file from your bank. Your transactions never leave your computer.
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
        How it was built
      </a>
    </>
  );
}
