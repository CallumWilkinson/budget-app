# How it was built

Callum Wilkinson, a self-taught developer, chose the architecture, the testing rules and the quality bar for Budget Ledger, and decides what it does. AI agents (Claude Code) wrote the code to that design. Callum doesn't review it line by line: the design puts automated gates and independent reviews in that place. This page explains how that works, and where it still falls short. There is a [shorter version to tap through](https://callumwilkinson.github.io/budget-app/#/built) too.

## The idea: check the result, not the author

Reading every line is the usual safety net for code. Here the safety net is a set of automated gates that every change must pass before it is merged. An agent can't argue with a gate, get tired of it or forget it.

1. **Agree on the outcome.** Each milestone lists what should be true when it is done, in plain English.
2. **Test the behaviour.** The agent turns those points into tests that read as sentences: given this, when that happens, then this is the result.
3. **Run the gates.** `scripts/check.sh` runs the same checks on a computer and in GitHub Actions, which adds a CodeQL security scan.
4. **Get a second opinion.** A fresh agent, which hasn't seen the first one's reasoning, writes down what it expects and then compares it with the change.
5. **Merge only what was checked.** A script merges one exact commit, and only when its checks passed. A separate alarm looks at main afterwards.

## The gates

The [README](../README.md#quality-gates) lists them all. These do the most work:

- **Mutation testing** makes small mistakes in the code on purpose and expects a test to fail for each one. It measures whether the tests would notice a bug, which coverage alone can't.
- **Random money tests** take thousands of random budgeting actions and check that no cent ever appears or vanishes.
- **Architecture tests** stop the money rules from depending on the database, the web or the clock.
- **End-to-end tests** use the finished app in a phone-sized browser, and check every screen for accessibility problems in light and dark mode.

The gates are frozen. An agent that wants to change one needs Callum's own approval on GitHub, so it can't quietly weaken a failing check. In a trial, an agent added the approval itself, and the check refused it ([#45](https://github.com/callumwilkinson/budget-app/pull/45)). That makes cheating hard, not impossible: see the audit below.

## Do the gates work? Planted bugs

For each milestone, an agent opened a pull request with a realistic mistake in it and no hint in the tests. None was merged.

| Milestone | The mistake | What happened |
| --- | --- | --- |
| 1. Money rules | Overspending is forgotten at the end of the month | Caught by 3 tests, 2 of them random money tests ([#52](https://github.com/callumwilkinson/budget-app/pull/52)) |
| 2. API and saved data | The activity list shows every household's entries | Caught by 4 tests against a real database ([#53](https://github.com/callumwilkinson/budget-app/pull/53)) |
| 3. Web app | In the morning, the app fills in yesterday's date | Caught by the test for exactly that moment ([#54](https://github.com/callumwilkinson/budget-app/pull/54)) |
| 4. Bank import | A transfer isn't recognised in the second account's file, so it would be counted twice | Caught by the test that previews such a transfer ([#55](https://github.com/callumwilkinson/budget-app/pull/55)) |

## What the second opinion found

Fresh reviewers found real problems that every gate had passed. Some examples:

- After one person signed out, the next person on the same phone could briefly see the first one's money.
- Money going out was read as money coming in for one kind of bank file.
- Many password guesses sent at the same moment got past the limit on wrong passwords.
- Typing a date showed the wrong days along the way.
- A goal of $600, typed after a filled-in 0.00, could be saved as $6,000 ([#73](https://github.com/callumwilkinson/budget-app/pull/73)).

Each became a fix with a test. This is the strongest argument for keeping a reviewer as well as the gates: tests only check what somebody thought of.

## What the safety audit found

When the repository went public, an agent was asked to break through the gates in a throwaway copy. It found ways to hide something from the check meant to catch it:

- A git settings file could hide a leaked password from the secret scan, or an untidy file from the formatting check.
- An unusual character could hide a line that switches a rule off.
- The merge script trusted any check with the right name, and another workflow could have added one.

Each trick found now fails a check or needs Callum's approval. Two limits remain:

- An agent can still change what a test expects, so the gates show that the code and its tests agree, not that both are right.
- GitHub's lock on main goes by the names of the checks, and a pull request against another branch can run that branch's weaker checks. An agent set on cheating could use either to get a change in. A weekly review from outside the repository looks for such a merge afterwards.

## How the app works

Nothing is ever overwritten. The app saves what happened, such as "$50 assigned to Groceries", and works out every balance by replaying those events. That is called event sourcing, and it makes two features cheap: undoing a mistake keeps an honest history, and **Look back** shows the budget as it stood on any day by stopping the replay there.

The code is in four layers that only depend inwards. [The decision records](adr) explain each choice and what it costs.

## What didn't go smoothly

- **The first commits were rewritten.** The first milestone landed as one big change. The same day, it was rebuilt as 61 small commits ([#10](https://github.com/callumwilkinson/budget-app/pull/10) to [#21](https://github.com/callumwilkinson/budget-app/pull/21)), so that the history explains each step. The files stayed identical.
- **The checks got slow.** Mutation testing the web app came within a minute of its time limit. Part of the fix was better tests and simpler code, because every mistake that no test noticed cost the most time. Later, several machines shared the work.
- **The automatic review comment is unreliable.** It sometimes finishes without saying anything, so a fresh agent's review stands in for it.
- **GitHub couldn't lock the main branch at first.** That needs a paid plan while a repository is private, so a merge script and an alarm stood in for it. The lock and GitHub's CodeQL security scan came when the repository went public.
- **Gates can't judge taste.** They can't tell whether a screen is pleasant or a feature is worth having. That is still a person's job. The code to host the app on a server had passed every gate when Callum chose to run it in each visitor's browser instead, so that no server holds their transactions ([ADR 11](adr/0011-a-browser-edition-without-a-server.md)).
