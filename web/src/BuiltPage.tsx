import { Back } from './Back';
import { Fragment, useState, type ReactNode } from 'react';

const repository = 'https://github.com/callumwilkinson/budget-app';

const guards = {
  checks: 'Automatic checks',
  reviewer: 'A second AI, reviewing it',
  human: 'Human reviewer',
};

type Guard = keyof typeof guards;

/** For people who want to know how the app was made, such as recruiters. */
export function BuiltPage() {
  return (
    <main>
      <title>AI workflow used to build this app · Budget Ledger</title>
      <Back />
      <h1>How this app was engineered with AI agents</h1>
      <p>
        Callum Wilkinson, a self-taught developer, chose the architecture, the
        testing rules and the quality bar. AI agents (Claude Code) wrote the
        code to that design. Instead of relying on somebody reading every line,
        each change has to pass automatic checks, and a second agent reviews it.
      </p>
      <Stories />
      <section className="group">
        <h2>What Callum decided</h2>
        <ul className="rows">
          <li className="change">
            <strong>The architecture</strong>
            <span>
              Event sourcing in C# and .NET, with PostgreSQL and React. The
              money rules sit in the middle and know nothing about the web or
              the database, and a check fails if that changes.
            </span>
          </li>
          <li className="change">
            <strong>How it is tested</strong>
            <span>
              Behaviour first: given this, when that happens, then this is the
              result. Each test checks one thing.
            </span>
          </li>
          <li className="change">
            <strong>The quality bar</strong>
            <span>
              Tests cover at least 90% of the core code. In the money rules and
              the screens, they also have to notice at least 80% of the mistakes
              that a tool makes on purpose.
            </span>
          </li>
          <li className="change">
            <strong>Who may change the rules</strong>
            <span>
              An agent that wants to change a check needs Callum’s own approval
              on GitHub.
            </span>
          </li>
        </ul>
      </section>
      <section className="group">
        <h2>How a change gets in</h2>
        <ol className="card steps">
          <li>
            <strong>Callum sets the goal.</strong> Each milestone starts with a
            short list, in plain English, of what should be true when it is
            done.
          </li>
          <li>
            <strong>An agent writes tests and code.</strong> The tests come from
            that list, so they check what was asked for and not just what was
            written.
          </li>
          <li>
            <strong>A second agent reviews it.</strong> It hasn’t seen the first
            one’s reasoning. It writes down what it expects before it reads the
            change.
          </li>
          <li>
            <strong>Automatic checks run on GitHub.</strong> One failure is
            enough to keep the change out.
          </li>
          <li>
            <strong>A script merges it.</strong> It takes only the exact version
            that passed. An alarm looks at the result afterwards.
          </li>
        </ol>
      </section>
      <section className="group">
        <h2>The checks that do the most</h2>
        <ul className="rows">
          <li className="change">
            <strong>Breaking the code on purpose</strong>
            <span>
              A tool changes one small thing at a time, such as “more than” to
              “at least”, and expects a test to fail.
            </span>
          </li>
          <li className="change">
            <strong>Random budgets</strong>
            <span>
              Thousands of random actions, and not one cent may appear or
              vanish.
            </span>
          </li>
          <li className="change">
            <strong>Using the finished app</strong>
            <span>
              A browser the size of a phone taps through it, and looks for
              accessibility problems in light and dark mode.
            </span>
          </li>
        </ul>
        <p>
          To test the checks, an agent planted four realistic bugs, one for each
          milestone that built the app. Tests caught all four.
        </p>
      </section>
      <section className="group">
        <h2>What didn’t go smoothly</h2>
        <ul className="rows">
          <li className="change">
            <strong>Some real bugs passed every check</strong>
            <span>
              The guessing game above has two of them. The second agent’s review
              caught them, which is the best argument for keeping it.
            </span>
          </li>
          <li className="change">
            <strong>The checks got slow</strong>
            <span>
              The slowest one nearly ran out of time. Now eight machines share
              it.
            </span>
          </li>
          <li className="change">
            <strong>Checks have no taste</strong>
            <span>
              They can’t say if a screen is pleasant or a feature is worth
              having. That is still a person’s job.
            </span>
          </li>
        </ul>
      </section>
      <p className="more">
        <a href="#/how">How this app works</a>
        <a href={`${repository}/blob/main/docs/how-it-was-built.md`}>
          The full story
        </a>
        <a href={`${repository}/pulls?q=is%3Apr`}>Every change</a>
        <a href={repository}>The code</a>
      </p>
    </main>
  );
}

/** One story at a time, so that people guess before they read on. */
function Stories() {
  const [at, setAt] = useState(0);
  const stories = [
    <Story
      key="activity"
      stoppedBy="checks"
      pull={53}
      answer="Four tests failed, using a real database. An agent had planted this mistake on purpose, to see if anything would notice."
    >
      A change to the activity list shows everybody’s spending to everybody.
    </Story>,
    <Story
      key="goal"
      stoppedBy="reviewer"
      pull={73}
      answer="No test had noticed. The reviewer used the running app like a person would, and typed into a box that already said 0.00. The fix came with a new test."
    >
      Somebody sets a goal of $600 for groceries. The app can save $6,000.
    </Story>,
    <Story
      key="approval"
      stoppedBy="checks"
      pull={45}
      answer="GitHub records that the approval came through an AI’s app and not from Callum’s own tap, and a check reads that record. This was a trial, to prove that it works."
    >
      An agent changes a protected file, then adds Callum’s approval itself.
    </Story>,
    <Story
      key="sign-out"
      stoppedBy="reviewer"
      pull={50}
      answer="No test had noticed. A test only checks what somebody thought of. Now each person’s data is thrown away when they sign out."
    >
      One person signs out. The next person on that phone can briefly see the
      first one’s money.
    </Story>,
    <Story
      key="server"
      stoppedBy="human"
      answer="The code for it was ready and every check had passed. Callum chose to run the whole app inside each visitor’s browser instead, so nobody else holds their transactions."
    >
      The plan is to put the app on a server, which would store strangers’ bank
      transactions.
    </Story>,
  ];

  return (
    <section className="group">
      <h2>Guess who stopped it</h2>
      <p>Five true stories from this project.</p>
      {/* Read out by screen readers: each answer, and the next story. */}
      <div className="group" aria-live="polite">
        {/* The key makes it new for each story, so that screen readers read all of it and not just the number. */}
        <p key={at} className="muted">
          Story {at + 1} of {stories.length}
        </p>
        {stories[at]}
      </div>
      <button
        type="button"
        onClick={() => {
          setAt((at + 1) % stories.length);
        }}
      >
        {at + 1 < stories.length ? 'Next story' : 'Back to the first story'}
      </button>
    </section>
  );
}

function Story({
  stoppedBy,
  pull,
  answer,
  children,
}: {
  stoppedBy: Guard;
  /** The pull request where it happened, if there was one. */
  pull?: number;
  answer: string;
  children: ReactNode;
}) {
  const [guess, setGuess] = useState<Guard>();

  return (
    <div className="card">
      <p>{children}</p>
      <fieldset className="kinds guards">
        <legend>Who stopped it?</legend>
        {(Object.keys(guards) as Guard[]).map((guard) => (
          <button
            key={guard}
            type="button"
            aria-pressed={guess === guard}
            onClick={() => {
              setGuess(guard);
            }}
          >
            {guards[guard]}
          </button>
        ))}
      </fieldset>
      {/* The key makes a changed answer new, so that screen readers read all of it again. */}
      {guess && (
        <Fragment key={guess}>
          <p>
            <strong>
              {guess === stoppedBy ? 'Yes: ' : 'No, it was: '}
              {guards[stoppedBy]}
            </strong>
          </p>
          <p>{answer}</p>
          {pull && (
            <a href={`${repository}/pull/${String(pull)}`}>See it on GitHub</a>
          )}
        </Fragment>
      )}
    </div>
  );
}
