import { HowModel } from './HowModel';

/** For visitors who want to know how the app works inside, such as other developers. */
export function HowPage() {
  const code = 'https://github.com/callumwilkinson/budget-app';

  return (
    <main className="how">
      <title>How it works · Budget Ledger</title>
      <a href="#/spending">‹ Back to the app</a>
      <h1>How this app works</h1>
      <p>
        It never saves a balance. It saves what happened, and works out every
        number from that list. Try it on this small model, which is separate
        from your own budget.
      </p>
      <HowModel />

      <h2>What happens when you tap</h2>
      <p>
        The money rules are written in C#. The same code runs on a server, or
        inside your browser as WebAssembly.
      </p>
      <Layers />
      <ol className="card steps">
        <li>
          <strong>The page</strong> asks to put $50 in Groceries, in whole
          cents.
        </li>
        <li>
          <strong>Application</strong> adds today’s date and loads the list of
          what happened.
        </li>
        <li>
          <strong>Domain</strong> replays the list and checks the rules. It
          answers with a new event, or refuses with a reason.
        </li>
        <li>
          <strong>The outside layer</strong> saves the event: in the browser’s
          own storage, or in PostgreSQL on a server.
        </li>
        <li>
          <strong>The page</strong> asks again for everything it shows.
        </li>
      </ol>

      <h2>Choices, and what they cost</h2>
      <section className="card">
        <h3>Events instead of balances</h3>
        <p>
          Undo, looking back and an honest history come almost for free. The
          cost: a saved event can never be renamed, because old budgets must
          still open.
        </p>
        <a
          href={`${code}/blob/main/docs/adr/0002-event-sourcing-with-marten.md`}
        >
          Why event sourcing
        </a>
      </section>
      <section className="card">
        <h3>One ledger for a household</h3>
        <p>
          Two people can’t both put the last $50 in an envelope, because each
          change is checked against the whole budget. The cost: changes in one
          household wait for each other.
        </p>
        <a
          href={`${code}/blob/main/docs/adr/0007-one-ledger-and-the-money-rules.md`}
        >
          Why one ledger
        </a>
      </section>
      <section className="card">
        <h3>A version without a server</h3>
        <p>
          The browser version never sends your transactions anywhere, and a test
          checks that. The cost: a first visit downloads about 5 MB, and only
          you can keep a backup.
        </p>
        <a
          href={`${code}/blob/main/docs/adr/0011-a-browser-edition-without-a-server.md`}
        >
          Why it runs in your browser
        </a>
      </section>

      <h2>Who made it</h2>
      <p>
        Callum Wilkinson chose the architecture, the testing rules and the
        quality bar. AI agents (Claude Code) wrote the code to that design, and
        every change has to pass the checks first.
      </p>
      <div className="more">
        <a href={`${code}/blob/main/docs/how-it-was-built.md`}>
          How it was built
        </a>
        <a href={code}>See the code on GitHub</a>
      </div>
    </main>
  );
}

function Layers() {
  return (
    <svg
      className="layers"
      viewBox="0 0 340 250"
      role="img"
      aria-label="The page talks to one of two outside layers: a server with PostgreSQL, or this browser with its own storage. Both use the same Application layer, which uses the same Domain layer with every money rule."
    >
      <path d="M130 44L95 72M210 44L245 72M95 120L130 146M245 120L210 146M170 184V202" />
      <rect x="90" y="6" width="160" height="38" rx="8" />
      <rect x="10" y="74" width="150" height="46" rx="8" />
      <rect x="180" y="74" width="150" height="46" rx="8" />
      <rect x="60" y="148" width="220" height="36" rx="8" />
      <rect className="core" x="60" y="204" width="220" height="42" rx="8" />
      <text x="170" y="30">
        The page (React)
      </text>
      <text x="85" y="94">
        A server
      </text>
      <text x="85" y="111">
        PostgreSQL
      </text>
      <text x="255" y="94">
        This browser
      </text>
      <text x="255" y="111">
        its own storage
      </text>
      <text x="170" y="171">
        Application: the same C#
      </text>
      <text className="on-core" x="170" y="230">
        Domain: every money rule
      </text>
    </svg>
  );
}
