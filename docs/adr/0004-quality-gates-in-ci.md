# 4. Quality gates enforced in CI, not by reviewers

- Status: Accepted
- Date: 2026-12-19

## Context

The owner doesn't review changes line by line. Claude Code Project threads in the cloud ignore a repository's `.claude/settings.json` hooks, so those hooks can't enforce anything there. Hooks in a plugin turned on for the owner's claude.ai account can run in them ([how plugins load](https://code.claude.com/docs/en/plugins/loading), [where their hooks run](https://code.claude.com/docs/en/plugins/mods/overview)), but the gates don't depend on them, because they live outside this repository.

## Decision

`scripts/check.sh` is the single definition of the gates, apart from CodeQL (ADR 0010); CI runs it in parallel jobs and a final `quality-gate` job passes only when all of them pass. PRs merge only when `quality-gate`, `frozen-gates` and `commit-messages` are green (see ADR 0010 for how that is enforced). The gates:

- Build: warnings as errors, nullable, recommended .NET analyzers, code style enforced, `dotnet format`.
- Tests: unit, architecture (NetArchTest), integration (Testcontainers PostgreSQL), Playwright e2e at a phone viewport against Docker Compose and the browser edition, and e2e of the real Windows app (its own `windows` suite, which needs Windows).
- Deterministic Domain: an architecture test reads the compiled Domain and fails on the clock, the machine's time zone, randomness, files or floating point. Microsoft's BannedApiAnalyzers was tried first, but it missed `double` as a return type, `cents * 1.5` and `Math.Sqrt(cents)`.
- Coverage: 90% line and branch on Domain and Application (coverlet thresholds).
- Mutation: Stryker.NET on Domain, breaking below 80%. After a merge, CI on main skips both mutation tests when `scripts/check_merge.sh` confirms that the PR's checks passed on exactly the same files. The weekly run repeats everything.
- Test conventions: BDD names, Given/When/Then comments, one assertion per test that always runs and can fail, no skipped, focused or retried tests (`scripts/check_test_conventions.py`, with its own good and bad examples in `scripts/test_check_test_conventions.py`).
- Nothing-ran guards: a C# project missing from the solution, a C# test project with no tests, a web test that runs no assertion, and a secret scan that read no history (or only part of it) all fail instead of passing.
- Frozen gate files: a PR changing them fails unless it has the `gates-approved` label (`scripts/check_frozen_gates.sh`). A `pull_request` workflow runs the PR's own copy of its workflow and scripts, so the guard runs from main's copy in a separate `pull_request_target` workflow, as the `frozen-gates` check. It never checks out or runs the PR's code. A PR can add its own check called `frozen-gates`, so the merge scripts read only the runs that used main's copy. The label counts only if Callum added it on github.com after the latest push to the PR's branch (`scripts/check_approval.py`), so approval covers what gets merged and nothing pushed later. Claude works under Callum's account, but GitHub records which app added a label, and the check refuses those.
- Removed tests: a test that existed when the branch left main but is gone from the PR's branch fails `frozen-gates` unless the PR description says why it went (`scripts/check_removed_tests.py`, run from main's copy). It compares test names, so it doesn't see a weakened test or a dropped data row; mutation testing and review cover those.
- Commit messages: the PR title and every commit follow Conventional Commits, because the squash merge puts the title or a lone commit's message on main (`scripts/check_commit_messages.sh`). It runs as the separate `commit-messages` check so that editing a PR's title reruns only this check.
- Project files: `.csproj` and `Directory.Packages.props` files may hold only plain references, so they can't override the frozen build settings (`scripts/check_project_files.py`).
- No opt-outs: code can't exclude itself from coverage, mutation testing, analyzers, the TypeScript compiler, Knip or the secret scan (`scripts/check_escape_hatches.py`), and ESLint ignores inline disable comments (`noInlineConfig`).
- Web: TypeScript strict, ESLint zero warnings, Prettier, Vitest, dependency-cruiser layer rules, Knip (no unused files, exports or packages), StrykerJS mutation score of at least 80%.
- Extra C# analyzers: Meziantou.Analyzer and Roslynator (all Roslynator rules as warnings). `MA0004` (ConfigureAwait) is off because ASP.NET Core and xUnit have no synchronization context.
- AI review: the Claude Code GitHub Action runs Claude Code's built-in `/code-review` at high effort on each PR, using the owner's subscription token. It is advisory, not part of `quality-gate`, because it needs a secret only the owner can add; agents must answer its findings before merging. It reviews the first ready version of each PR only, to save the owner's plan limits; a fresh subagent reviews later pushes. Until 2026-12-29 it ran the code-review plugin, which is told to leave out problems that depend on certain inputs. In a trial both caught four planted bugs, but only the built-in review found four real bugs in a merged PR (#116) that the plugin had passed.
- Workflows: actionlint finds mistakes and zizmor finds unsafe settings, such as a PR title used as code. The one exception is the `pull_request_target` trigger in `frozen-gates.yml`, which is safe because that workflow never runs the PR's code.
- Security: CodeQL on the C#, TypeScript, Python and workflow files, failing on any finding, every .NET security analyzer rule, NuGet audit and `npm audit` with no vulnerable packages, gitleaks secret scan, Dependabot updates (minor and patch only; major versions are planned changes). Workflow actions are pinned to exact commits, and gitleaks, actionlint and zizmor to exact digests, so a moved tag can't change what CI runs. Dependabot waits until a version is a week old.

Test framework choice: xUnit v2 on VSTest, because Stryker.NET 5.2 could not activate mutants with xUnit v3 (it scored 0%). TypeScript is pinned to 6.0 because typescript-eslint does not yet support TypeScript 7.

## Consequences

The gates are frozen after Milestone 0 and change only with the owner's approval. CI takes several minutes per PR; that is the price of not needing a reviewer. Checks still can't prove a feature behaves as intended, so the agent also tries a change to what the app does in the running app before its PR (the `verify` skill).
