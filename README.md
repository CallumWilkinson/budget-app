# budget-ledger

**A truly private budgeting app.** Add a transaction history from your bank and see what you spend it on. There is no account to make, and your data never leaves your device.

**[Try it in your browser](https://callumwilkinson.github.io/budget-app/).** It has example money to look around with, works without the internet after the first visit, and keeps what you enter in that browser only.

![Somebody opens the app, looks around the example money with the menu, adds a made-up bank file, sees their spending by category and moves a shop to Health, while a counter says "Sent to the internet: 0"](docs/demo.png)

## Three ways to use it

| | Where your budget is | What you need |
| --- | --- | --- |
| **[In your browser](https://callumwilkinson.github.io/budget-app/)** | in that browser | nothing |
| **Windows app** (on its way to the Microsoft Store) | in one file on your computer | Windows 11, or Windows 10 from version 2004 |
| **[On your own computer with Docker](#run-it)**, for developers and for sharing a budget at home | in PostgreSQL on that computer | Docker |

## Why I built this

There are plenty of budgeting apps, and many want you to link your bank account. I never felt comfortable giving a company I don't know a view of everything I spend.

So I built one that doesn't ask. You download a file from your bank, open it in the app, and see where your money went. Your transactions never leave your computer, there's no account to make, and after your first visit it works with the internet unplugged.

It's free and open source, so anyone can check how it works.

## Check it yourself

You don't have to take its word for it:

- **Turn off your internet** once it has opened, then add your bank file. It still works.
- **Watch the counter** on every page. It counts the requests that the page makes, other than fetching the app itself.
- **The page is locked in.** Its [security policy](web/vite.config.ts) tells the browser to refuse its requests to other sites.
- **[A test](web/e2e/browser/edition.spec.ts) checks every change,** and nothing merges when adding a bank file or saving money sends something.

The small print: GitHub hosts the page and [logs the IP address](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages) of everyone who opens it, but never gets your transactions. The budget is only in your browser, so keep a backup.

## Under the hood

It is event-sourced envelope budgeting in C# (.NET 10) and React, in Australian dollars, designed for phones first. The C# itself runs inside the browser, as WebAssembly. **[See how it works](https://callumwilkinson.github.io/budget-app/#/how)**, with a small model to tap through.

![Four phone screens: where the money went, this month's envelopes, everything under More, and the budget in dark mode](docs/screens.png)

It also shows how to engineer an app with AI agents. Callum Wilkinson, a self-taught developer, chose the architecture, the testing rules and the quality bar, and Claude Code writes the code to that design. In place of line-by-line review, every pull request must pass automated gates before it can merge, and a second AI agent reviews the changes that agents write. **[See the AI workflow used to build this app](https://callumwilkinson.github.io/budget-app/#/built)**, or read [the full story](docs/how-it-was-built.md) and [the brief](docs/spec.md).

## What it does

What you need every week is under three tabs: Spending, Budget and Activity. More lists everything else, with a line on what each one is for.

- **Budget:** share your money out between envelopes, in groups if you like, move it between them, and see what is ready to assign. Start with the usual envelopes in one tap. Share out your pay on one screen. Fill a new month the same as the last one, or set goals (so much every month, or an amount by a certain month), and put in what they all need with one tap. Cover overspending with another.
- **Record:** add spending (and see what its envelope has left), income, refunds and transfers, or split one purchase between envelopes. Fix or undo a mistake, start a new entry from one you had before, or find some from any month and see what they came to.
- **Bills:** list what you pay regularly, your pay, and what you move to savings. The budget reminds you a week before each one is due, when an envelope has too little for its bills, and when an account will run out. It spots what you pay regularly and offers to add it, and the list says what your bills cost in an average month and how much is still to pay and to come in this month. Save up for a big one with one tap. Put them all in your phone's calendar, with a reminder the day before. Look two months ahead to see how low each account will get.
- **Bank:** import your bank's CSV file. The app suggests envelopes, ticks off the bills it paid, spots what is already there (even when the bank dates it a few days later), asks what was in the account so that the budget starts from the right amount, and lets you correct an account that doesn't match the bank.
- **Look back:** see where the money went over six months and how this month compares with the last one by the same day, what you spent the most on, what came in and went out, a whole year (such as a financial year) at once, the whole budget as it stood on any day, or every change, step by step, with who made it.
- **Share (server edition only):** invite the rest of the household with a link. Changes made at the same moment never spend the same dollar twice.
- **Keep:** download every entry as a spreadsheet, back up and restore the whole budget (browser edition and Windows app), and add the app to your phone's home screen.

## Architecture

There are three editions with the same screens and the same money rules. In the **browser edition** everything runs and stays in the browser:

```mermaid
flowchart LR
    subgraph browser["Your browser"]
        screens["React + TypeScript"] --> wasm["Browser<br/>C# as WebAssembly"]
        wasm --> local["Local<br/>answers like the API"]
        local --> app["Application"] --> domain["Domain"]
        screens --> saved[("The browser's database<br/>events, one line each")]
    end
```

The **Windows app** is a small C# window around those same pages. It keeps the events in one file instead of the browser's database, so clearing the browser's data can't delete them ([why](docs/adr/0012-a-windows-app-around-the-same-pages.md)).

The **server edition** is for a household that wants to share a budget on its own computer:

```mermaid
flowchart LR
    phone["Phone browser<br/>React + TypeScript"] --> proxy["nginx"]
    proxy --> api["Api<br/>ASP.NET Core minimal APIs,<br/>also serves the web pages"]

    subgraph backend["Backend (.NET 10)"]
        api --> infra["Infrastructure<br/>PostgreSQL, Marten, health checks"]
        api --> app["Application<br/>commands and queries (CQRS)"]
        infra --> app
        app --> domain["Domain<br/>events, aggregates, Money"]
    end

    infra --> db[("PostgreSQL<br/>event store")]
```

Dependencies point inwards only; architecture tests fail the build otherwise. One test sends the same requests to the server and the browser edition and compares every answer, so they can't drift apart. Decisions are recorded in [docs/adr](docs/adr).

## Quality gates

Every pull request runs [`scripts/check.sh`](scripts/check.sh) in CI. The `quality-gate` check passes only if all of these pass, except the two rows marked as separate checks:

| Gate | Tool |
| --- | --- |
| Build with warnings as errors, nullable, analyzers, code style | .NET SDK, `dotnet format` |
| Nothing leaves the browser edition while it is used | Playwright, the page's security policy, architecture test |
| Unit, architecture and integration tests | xUnit, AwesomeAssertions, NetArchTest, Testcontainers |
| Domain uses no clock, randomness, files or floating point | architecture test on the compiled code (Mono.Cecil) |
| 90% line and branch coverage on Domain and Application | coverlet |
| 80% mutation score on Domain | Stryker.NET |
| BDD test names, Given/When/Then, one assertion per test | `scripts/check_test_conventions.py` |
| Strict TypeScript, zero-warning lint, formatting, unit tests | tsc, ESLint, Prettier, Vitest |
| Frontend layer rules, unused code, 80% mutation score | dependency-cruiser, Knip, StrykerJS |
| Extra C# analyzers | Meziantou.Analyzer, Roslynator |
| AI review comment on the first ready version of each PR; it skips some, such as Dependabot PRs (advisory) | Claude Code GitHub Action with the built-in `/code-review` |
| End-to-end tests at a phone viewport on the full Docker stack and the browser edition | Playwright |
| End-to-end test of the real Windows app, on Windows (in CI only) | Playwright |
| No skipped tests; frozen gate files change only with the owner's `gates-approved` label | convention checker, `scripts/check_frozen_gates.sh` (run from main's copy as the separate `frozen-gates` check) |
| PR titles and commit messages follow Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:` and so on), in the separate `commit-messages` check | `scripts/check_commit_messages.sh` |
| Every commit on main is exactly what a PR's checks passed (reported after the merge) | `scripts/check_merge.sh` in the `merge-alarm` workflow |
| Project files hold only references, so they can't override build settings | `scripts/check_project_files.py` |
| No in-code opt-outs from coverage, mutation testing, analyzers, ESLint, TypeScript, Knip or the secret scan | `scripts/check_escape_hatches.py`, ESLint `noInlineConfig` |
| GitHub workflows have no mistakes or unsafe settings | actionlint, zizmor |
| Security: static analysis, vulnerable packages, leaked secrets | CodeQL (in CI only), .NET security analyzers, NuGet audit, npm audit, gitleaks, Dependabot |

## Run it

The browser edition needs nothing: [open it](https://callumwilkinson.github.io/budget-app/). To build it yourself, with the .NET 10 SDK and Node 22:

```bash
(cd web && npm ci) && scripts/build_browser.sh
(cd web && npx vite preview --outDir ../artifacts/browser)
```

The Windows app is the same pages in a window of its own. After `scripts/build_browser.sh`, on Windows (in Git Bash):

```bash
scripts/build_windows.sh && artifacts/windows/BudgetLedger.Windows.exe
```

The server edition needs Docker.

```bash
docker compose up --build
```

Then open http://localhost:8080, create an account with any email, and choose "Try it with example money" to look around. The API is at http://localhost:5080 and http://localhost:5080/health reports database connectivity.

To run every quality gate locally, except the Windows app's (needs the .NET 10 SDK, Node 22, Python 3 and Docker):

```bash
scripts/check.sh
```

## Project layout

```text
src/       BudgetLedger.Domain, .Application, then .Infrastructure and .Api (server) or .Local and .Browser, and .Windows
tests/     unit, architecture and integration test projects
web/       React app, Vitest unit tests, Playwright e2e tests
scripts/   check.sh (all gates) and the test-convention checker
docs/      spec, ADRs and repository settings
```

## Roadmap

0. Foundations (done)
1. Domain: accounts, categories and monthly budgets as events (done)
2. API and persistence: Marten, projections, endpoints, sign-in (done)
3. Frontend: accounts, quick-add transaction, month view, move money (done)
4. Showcase: bank CSV import, "as of" history view, spending report (done)
5. Extras: sharing with a link, goals, groups, regular bills, finding and fixing entries, downloads (done)
6. Private and offline: the browser edition (done), a bank file first (done), a page that shows that nothing is sent (done), a Windows app

## Licence

[MIT](LICENSE)
