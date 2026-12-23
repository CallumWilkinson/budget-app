# budget-ledger: project spec

This spec comes from Callum's planning chat on 2026-12-19. It is the source of truth for scope, stack and quality gates. Change it only with Callum's approval.

## Goal

A portfolio piece for junior/mid C#/.NET roles, built by AI agents as autonomously as possible. Callum directs the project from the Claude mobile app and by design doesn't review changes line by line, so quality must come from automated checks and tools, not diff review.

## Product

An event-sourced envelope budgeting app ("budget-ledger"): mobile-first, Australian dollars (AUD), one household.

## Stack

- .NET LTS (currently .NET 10), ASP.NET Core
- Marten event store on PostgreSQL
- CQRS layers: Domain, Application, Infrastructure, Api
- React + TypeScript + Vite + React Query
- ASP.NET Core Identity
- Docker Compose, GitHub Actions
- Fly.io from Milestone 4

## How the work runs

- A Claude Code Project with a coordinator and cloud threads; the GitHub repository has the Claude GitHub App installed. GitHub auto-merge isn't available on a private repository on the free plan (ADR 0005).
- Milestone check-ins: Claude posts a plain-English plan before each milestone and waits for Callum's go-ahead.
- Within a milestone, threads open small PRs that merge only when the `quality-gate`, `frozen-gates` and `commit-messages` CI checks pass. The repository is private on the free plan, so Claude merges green PRs itself (ADR 0005).
- At milestone end, Claude posts a phone-friendly summary with no code.
- Project threads read `CLAUDE.md` but ignore `.claude/settings.json` hooks, so enforcement lives in GitHub Actions.
- Use one workflow skill pack at a time; packs such as pstack, superpowers and gstack have conflicting instructions.
- The one skill pack is Ponytail (Callum, 2026-12-19): its instructions file is copied into `.claude/skills/ponytail/` so every Claude Code session in the repo loads it. Only that file is copied; the Claude PR review covers review.

## Quality gates

Frozen after Milestone 0. Never weaken without Callum's approval.

- C#: warnings as errors, nullable on, .NET analyzers (recommended), `dotnet format`.
- Tests: unit, integration (Testcontainers), architecture (NetArchTest) and Playwright end-to-end at a phone viewport.
- At least 90% coverage on Domain and Application.
- Stryker.NET mutation score at least 80% on Domain.
- Web: TypeScript strict, ESLint with zero warnings, Prettier, Vitest.
- Security: Dependabot, no vulnerable packages, no committed secrets. CodeQL was planned but can't run on a private repository on GitHub's free plan; all .NET security analyzers stand in for it (ADR 0005).
- Before each PR: run `scripts/check.sh` plus a fresh-subagent review of the diff.
- Added before the freeze (Callum, 2026-12-19): Meziantou.Analyzer and Roslynator on all C# projects; dependency-cruiser layer rules, Knip and StrykerJS (at least 80%) on the frontend; Claude Code GitHub Action PR review with the code-review plugin on Callum's subscription token (advisory).
- Added after the Milestone 0 audit (Callum, 2026-12-20): the frozen-file guard also runs from main's copy as `frozen-gates`; more files are frozen, including `CLAUDE.md` and `.claude/`; project files may hold only references; in-code gate opt-outs fail; the test-convention checker sees every test; workflow actions are pinned to exact commits; Dependabot proposes minor and patch updates only; Opus leads the Claude PR review.
- Added 2026-12-21 (Callum): PR titles and commit messages follow Conventional Commits (`feat:`, `fix:`, `docs:`, `refactor:` and so on), checked as `commit-messages`; Dependabot's use `build` and `ci`.
- Added 2026-12-23 (Callum): checks that ran nothing fail; tests that can't fail are refused; removing a test needs a written reason; this file and the architecture tests are frozen; an approval expires when the PR changes, and only Callum's own label counts; actionlint and zizmor check the workflow files (ADR 0006).
- Added at the start of Milestone 1: CsCheck property tests on Domain, and a Trivy scan of the API and web images that fails on high or critical vulnerabilities with a published fix.
- Planned for Milestone 3: axe accessibility checks in Playwright. OpenSSF Scorecard was dropped because it targets public repositories.
- C# tests use BDD naming (`Given_Context_When_Action_Then_ExpectedBehaviour`) with one Awesome Assertions assertion per test.

## Milestones

0. **Foundations:** repo layout, CLAUDE.md, `scripts/check.sh`, quality-gate CI, Dependabot, Docker Compose, health endpoint, placeholder UI, one test of each kind, README with Mermaid diagram, ADRs, repository settings steps for Callum.
1. **Domain:** accounts, categories, monthly budgets as events and aggregates, fully tested.
2. **API and persistence:** Marten, projections, CQRS endpoints, auth, integration tests.
3. **Frontend:** sign in, accounts, quick add transaction, month budget view, move money.
4. **Showcase and launch:** bank CSV import, "as of" date view rebuilt from events, spending report, Fly.io deploy, `docs/how-it-was-built.md`.

## Standing rules

- Ask Callum before any action that costs money, creates an account, or needs a secret or API key.
- Never commit secrets. Real secrets go only into GitHub encrypted secrets, which Callum adds himself.

## Known limits

- Automated checks won't catch a feature that passes every test but behaves wrongly, so from Milestone 4 Callum tests the staging app on his phone.
- If something needed is unreachable (a registry, secret or Docker), stop and say exactly what is missing. Don't mock or guess.

## Background research

- Ponytail (DietrichGebert/ponytail): makes agents write minimal code by reusing existing code, the standard library and platform features first.
- pstack (poteto; Claude port michael-denyer/pstack-claude): workflow skill stack (architect, deslop, interrogate, arena).
- Thermo-nuclear review (Cursor "Thermos" plugin): harsh correctness/security review plus strict code-quality review run as parallel subagents.
- Alternatives considered: Anthropic's code-review plugin, obra/superpowers, garrytan/gstack.
