# budget-ledger: project spec

This spec comes from Callum's planning chat on 2026-12-19. It is the source of truth for scope, stack and quality gates. Change it only with Callum's approval.

## Direction since 2026-12-24

Callum approved a new direction, which wins wherever this spec differs from it: an open source (MIT), private app where a person's transactions never leave their computer. No server holds other people's data, and Fly.io hosting is dropped. The app starts from three months of bank transactions in a CSV file and shows where the money goes. See ADR 0011. The steps are:

1. A browser edition that needs no server, keeps everything in the browser and doubles as the demo. Visitors may use their own file.
2. Bank file first: from the file to spending by category without any setup, and without any online AI.
3. A front page that shows that nothing is sent.
4. A Windows app through the Microsoft Store, with the data in one file on the computer.

## Goal

A portfolio project that shows how to direct AI agents to build a real .NET application safely. Callum decides what to build, sets the quality bar, and approves every change to the checks. By design Callum doesn't review changes line by line, so automated checks and independent AI reviews must catch the mistakes.

## Product

An event-sourced envelope budgeting app ("budget-ledger"): mobile-first, Australian dollars (AUD), one household.

## Product principles

Use these to decide whether something belongs in the app and how it should behave. The gates can't check them.

1. **Private.** A person's transactions stay on their own computer, or on a server they run themselves. A feature that needs to send them to anybody else doesn't get built.
2. **The bank's file comes first.** A file from the bank gives a useful answer before the app asks for any setup. Typing things in is always optional.
3. **Two questions.** The app answers "Where did my money go?" and "What can I still spend?". A new feature that helps with neither is left out.
4. **Every cent adds up.** The same number is the same on every page. A mistake can be undone, and the history stays.
5. **It suggests, the person decides.** The app never moves or sorts money without showing it, and a guess looks like a guess.
6. **Plain words, one hand.** No accounting terms. Everyday tasks work on a phone with one thumb, and a new page must earn its place.

## Stack

- .NET LTS (currently .NET 10), ASP.NET Core
- Marten event store on PostgreSQL
- CQRS layers: Domain, Application, Infrastructure, Api, plus Local and Browser for the browser edition. The Windows app is a window around the same pages (ADR 0012)
- React + TypeScript + Vite + React Query
- ASP.NET Core Identity
- Docker Compose, GitHub Actions
- Browser edition: the same C# as WebAssembly, on GitHub Pages

## How the work runs

- A Claude Code Project with a coordinator and cloud threads; the GitHub repository has the Claude GitHub App installed. The repository is public (Callum, 2026-12-24).
- Milestone check-ins: Claude posts a plain-English plan before each milestone and waits for Callum's go-ahead.
- Within a milestone, threads open small PRs that merge only when the `quality-gate`, `frozen-gates` and `commit-messages` CI checks pass. A ruleset on `main` enforces that, and Claude merges its own green PRs (ADR 0010).
- At milestone end, Claude posts a phone-friendly summary with no code.
- Project threads in the cloud read `CLAUDE.md` but ignore a repository's `.claude/settings.json` hooks, so enforcement lives in GitHub Actions.
- Use one workflow skill pack at a time; packs such as pstack, superpowers and gstack have conflicting instructions.
- The one skill pack is Ponytail (Callum, 2026-12-19): its instructions file is copied into `.claude/skills/ponytail/` so every Claude Code session in the repo loads it. Only that file is copied; the Claude PR review covers review.

## Quality gates

Frozen after Milestone 0. Never weaken without Callum's approval.

- C#: warnings as errors, nullable on, .NET analyzers (recommended), `dotnet format`.
- Tests: unit, integration (Testcontainers), architecture (NetArchTest) and Playwright end-to-end at a phone viewport.
- At least 90% coverage on Domain and Application.
- Stryker.NET mutation score at least 80% on Domain.
- Web: TypeScript strict, ESLint with zero warnings, Prettier, Vitest.
- Security: Dependabot, no vulnerable packages, no committed secrets. CodeQL fails on any finding, next to all .NET security analyzers (ADR 0010).
- Before each PR: run `scripts/check.sh` plus a fresh-subagent review of the diff.
- Added before the freeze (Callum, 2026-12-19): Meziantou.Analyzer and Roslynator on all C# projects; dependency-cruiser layer rules, Knip and StrykerJS (at least 80%) on the frontend; Claude Code GitHub Action PR review with the code-review plugin on Callum's subscription token (advisory).
- Added after the Milestone 0 audit (Callum, 2026-12-20): the frozen-file guard also runs from main's copy as `frozen-gates`; more files are frozen, including `CLAUDE.md` and `.claude/`; project files may hold only references; in-code gate opt-outs fail; the test-convention checker sees every test; workflow actions are pinned to exact commits; Dependabot proposes minor and patch updates only; Opus leads the Claude PR review.
- Added 2026-12-21 (Callum): PR titles and commit messages follow Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:` and so on), checked as `commit-messages`; Dependabot's use `build` and `ci`.
- Added 2026-12-23 (Callum): checks that ran nothing fail; tests that can't fail are refused; removing a test needs a written reason; this file and the architecture tests are frozen; an approval expires when the PR changes, and only Callum's own label counts; actionlint and zizmor check the workflow files (ADR 0006).
- Added at the start of Milestone 1: CsCheck property tests on Domain, and a Trivy scan of the API and web images that fails on high or critical vulnerabilities with a published fix.
- Added 2026-12-23: axe accessibility checks in Playwright. OpenSSF Scorecard was dropped while the repository was private.
- Added 2026-12-29 (Callum): a change to what the app does is tried in the running app before its PR (the `verify` skill), and the Claude PR review runs the built-in `/code-review high` instead of the plugin. In a trial both caught all four planted bugs, but only the built-in one found four real bugs in a merged PR that the plugin had passed.
- C# tests use BDD naming (`Given_Context_When_Action_Then_ExpectedBehaviour`) with one Awesome Assertions assertion per test.

## Milestones

0. **Foundations:** repo layout, CLAUDE.md, `scripts/check.sh`, quality-gate CI, Dependabot, Docker Compose, health endpoint, placeholder UI, one test of each kind, README with Mermaid diagram, ADRs, repository settings steps for Callum.
1. **Domain:** accounts, categories, monthly budgets as events and aggregates, fully tested.
2. **API and persistence:** Marten, projections, CQRS endpoints, auth, integration tests.
3. **Frontend:** sign in, accounts, quick add transaction, month budget view, move money.
4. **Showcase and launch:** bank CSV import, "as of" date view rebuilt from events, spending report, the app online (on GitHub Pages instead of Fly.io: ADR 0011), `docs/how-it-was-built.md`.

## Standing rules

- Ask Callum before any action that costs money, creates an account, or needs a secret or API key.
- Never commit secrets. Real secrets go only into GitHub encrypted secrets, which Callum adds himself.

## Known limits

- Automated checks won't catch a feature that passes every test but behaves wrongly, so the agent also tries a change to what the app does in the running app before its PR (the `verify` skill).
- If something needed is unreachable (a registry, secret or Docker), stop and say exactly what is missing. Don't mock or guess.

## Background research

- Ponytail (DietrichGebert/ponytail): makes agents write minimal code by reusing existing code, the standard library and platform features first.
- pstack (poteto; Claude port michael-denyer/pstack-claude): workflow skill stack (architect, deslop, interrogate, arena).
- Thermo-nuclear review (Cursor "Thermos" plugin): harsh correctness/security review plus strict code-quality review run as parallel subagents.
- Alternatives considered: Anthropic's code-review plugin, obra/superpowers, garrytan/gstack.
