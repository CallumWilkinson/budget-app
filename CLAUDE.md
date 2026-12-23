# CLAUDE.md

Rules for any agent working in this repository. Read `docs/spec.md` for scope and `docs/adr/` for past decisions.

## The owner

Callum runs this project from his phone and does not read code. Quality comes from automated gates, not human review. Explain results in plain English, without code, when talking to him.

## Before you open a PR

1. Run `scripts/check.sh` (all suites) and make it pass. It is exactly what CI runs, apart from the `frozen-gates` and `commit-messages` checks, which need the PR itself.
2. Ask a fresh subagent to review the diff for correctness, security and simplicity. Fix what it finds.
3. Keep PRs small: one concern each.
4. Write the PR title and every commit message as a Conventional Commit: `type(scope): description`, where the lowercase scope is optional and the type is `feat` (new behaviour), `fix` (bug fix), `docs`, `refactor`, `test`, `perf`, `style` (formatting only), `build` (dependencies, project and build files), `ci` (workflows and gate scripts), `chore` (anything else) or `revert`. Put `!` before the colon for a breaking change, for example `feat(domain)!: split accounts into envelopes`. A revert is `revert: <original title>`, not git's default `Revert "..."`. The `commit-messages` check (`scripts/check_commit_messages.sh`) enforces it, because the squash merge puts the title, or a lone commit's message, on main.

## Merging

The repository is private on GitHub's free plan, so GitHub can't require checks before merging (ADR 0005). Callum has asked Claude to merge its own PRs under this rule:

- Squash merge a PR only when the `quality-gate`, `frozen-gates` and `commit-messages` checks on its latest commit have all passed. `frozen-gates` runs main's copy of the frozen-file guard, so a PR can't switch it off by editing the guard or the workflows. Never merge on red, pending or skipped, and never merge a PR whose checks were cancelled.
- Never push directly to `main`.
- Dependabot PRs: `.github/dependabot.yml` asks only for minor and patch updates, grouped by ecosystem. Claude may squash-merge one under the same rule. An update to the workflow actions changes a frozen file, so it also needs the `gates-approved` label. Never merge a major-version update without Callum's approval.
- If the `Claude review` check ran on the PR, wait for it to finish before merging, then address every finding it posted (fix it, or reply with why it doesn't apply). If it failed (for example, Callum's usage limit was reached), tell Callum and merge only if `quality-gate`, `frozen-gates` and `commit-messages` are green. It reviews the first ready version of a PR only. Its check also shows green when it skipped (for example on Dependabot PRs, drafts, PRs that change the review workflow, or without its token), so only its comment on the PR shows that it reviewed.

## Ask Callum first

Stop and ask Callum before any action that costs money, creates an account, or needs a secret or API key. Real secrets go only into GitHub encrypted secrets, which Callum adds himself.

## Quality gates are frozen

The quality gates were frozen at the end of Milestone 0. `scripts/check_frozen_gates.sh` holds the list of frozen files: everything in `scripts/` and `.github/` (including the Dependabot config and the Claude review workflow), this file and `.claude/`, `docs/spec.md`, the architecture tests, `global.json`, the solution file, the .NET tool manifest, every `Directory.Build.*`, `.editorconfig`, `.globalconfig`, rule set and NuGet config file, the Domain and Application test `.csproj` files (their coverage thresholds), the Stryker configs, the gitleaks and npm config files, and the web ESLint, TypeScript, Prettier, Playwright, Vite, Vitest, Knip and dependency-cruiser configs. `scripts/check_project_files.py` limits every other `.csproj` and `Directory.Packages.props` to plain package, project and framework references, and rejects other files MSBuild would import (such as `.csproj.user` files or anything under `obj/`), so build settings can't be overridden there. `scripts/check_gate_wiring.sh` requires the exact gate scripts in `web/package.json` and rejects install and pre/post hooks. `scripts/check_escape_hatches.py` fails on in-code opt-outs (coverage exclusions, analyzer suppressions, generated-code markers, mutation-testing, Knip and secret-scan opt-outs, TypeScript ignore comments), and ESLint ignores inline disable comments and reports each one. Never weaken, skip, disable or work around them without Callum's explicit approval. Never skip or delete a failing test to get green. Removing or renaming any test needs a line in the PR description, `Removed test: <full name or title> - <why it is no longer needed>`; `scripts/check_removed_tests.py` enforces it from main's copy, as part of `frozen-gates`. Adding tests needs nothing extra. A PR that changes a frozen file fails CI unless it carries the `gates-approved` label, which only Callum applies or explicitly asks Claude to apply for that PR. The label approves the commits already in the PR: after another push it no longer counts, and has to be removed and added again. If a gate cannot run because something is unreachable (a registry, a secret, Docker), stop and say exactly what is missing. Never mock or guess around it.

## Architecture

- Event-sourced with Marten on PostgreSQL; CQRS.
- Layers depend inwards only: `Api -> Infrastructure -> Application -> Domain`. Architecture tests enforce this.
- Domain has no framework dependencies. Money is `Money` (whole cents, AUD); never use floating point for money.
- `scripts/check_gate_wiring.sh` fails if the analyzer packages or the web gate scripts are removed from `Directory.Packages.props` or `web/package.json`.
- Frontend layering rules live in `web/.dependency-cruiser.cjs`; Knip fails on unused files, exports and packages.
- Write the least code that works: follow the Ponytail skill (`.claude/skills/ponytail/`, copied from DietrichGebert/ponytail v5.4.0) on every coding task. No MediatR or AutoMapper. Where Ponytail differs from this file, this file wins: tests follow the test rules below (including their Given/When/Then comments), are as many as the coverage and mutation gates need, and are never replaced by runtime asserts.

## C# tests

- Behaviour-driven. Name tests `Given_Context_When_Action_Then_ExpectedBehaviour` (PascalCase segments).
- Each test has `// Given`, `// When` and `// Then` comments and describes one scenario.
- Exactly one Awesome Assertions assertion (one `.Should()` chain) per test. `scripts/check_test_conventions.py` enforces names, sections and the single assertion.
- Keep behaviourally significant inputs and expected values visible in the test body. Hide infrastructure (factories, HTTP clients, database queries) behind descriptive methods on an inherited test base, such as `GetHealthAsync()`. Base methods do work and fetch data; they never assert.
- When a comparison needs it, write strongly typed custom assertions using the Awesome Assertions extensibility pattern (`Should()` returning an assertion class deriving from `ReferenceTypeAssertions<TSubject, TAssertions>`, `[CustomAssertion]`, `because`/`becauseArgs`), in an `Assertions` folder. Only add the ones tests need.
- Integration tests use Testcontainers PostgreSQL through `PostgresApiFactory`. Use a fresh context or client when verifying persisted data.

## TypeScript tests

- Vitest unit tests and Playwright e2e titles read `Given ..., When ..., Then ...`, with `// Given`, `// When`, `// Then` comments and one `expect()` each.
- e2e tests run at a phone viewport against the Docker Compose stack.

## Secrets

Never commit secrets, tokens, connection strings for real environments, or `.env` files. Real secrets live only in GitHub encrypted secrets, added by Callum. The only credentials in the repo are the local-only Postgres ones in `docker-compose.yml` and `src/BudgetLedger.Api/Properties/launchSettings.json`. A gitleaks secret scan runs in CI.

## Commands

| What | Command |
| --- | --- |
| Everything CI runs | `scripts/check.sh` |
| One suite | `scripts/check.sh backend` (or `conventions`, `secrets`, `workflows`, `mutation`, `frontend`, `e2e`) |
| Run the full stack | `docker compose up --build` then open http://localhost:8080 |
| API only (needs Postgres) | `docker compose up db -d && dotnet run --project src/BudgetLedger.Api` |
| Web dev server | `cd web && npm run dev` |
