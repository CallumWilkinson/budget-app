# CLAUDE.md

Rules for any agent working in this repository. Read `docs/spec.md` for scope and `docs/adr/` for past decisions.

## The owner

Callum runs this project from his phone and does not read code. Quality comes from automated gates, not human review. Explain results in plain English, without code, when talking to him.

## Before you open a PR

1. Run `scripts/check.sh` (all suites) and make it pass. It is exactly what CI runs.
2. Ask a fresh subagent to review the diff for correctness, security and simplicity. Fix what it finds.
3. Keep PRs small: one concern each.

## Merging

Turn on auto-merge for each PR: it merges once the required `quality-gate` check passes, which branch protection on `main` enforces.

- Never push directly to `main`.

## Architecture

- Event-sourced with Marten on PostgreSQL; CQRS.
- Layers depend inwards only: `Api -> Infrastructure -> Application -> Domain`. Architecture tests enforce this.
- Domain has no framework dependencies. Money is `Money` (whole cents, AUD); never use floating point for money.
- Write the least code that works: reuse the standard library and platform features before adding a package or an abstraction. No MediatR or AutoMapper.

## C# tests

- Behaviour-driven. Name tests `Given_Context_When_Action_Then_ExpectedBehaviour` (PascalCase segments).
- Each test has `// Given`, `// When` and `// Then` comments and describes one scenario.
- Exactly one Awesome Assertions assertion (one `.Should()` chain) per test. `scripts/check_test_conventions.py` enforces names, sections and the single assertion.
- When a comparison needs it, write strongly typed custom assertions using the Awesome Assertions extensibility pattern (`Should()` returning an assertion class deriving from `ReferenceTypeAssertions<TSubject, TAssertions>`, `[CustomAssertion]`, `because`/`becauseArgs`), in an `Assertions` folder. Only add the ones tests need.

## Secrets

Never commit secrets, tokens, connection strings for real environments, or `.env` files. The only credentials in the repo are the local-only Postgres ones in `src/BudgetLedger.Api/Properties/launchSettings.json`.
