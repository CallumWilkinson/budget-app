# 5. Private repository on GitHub's free plan

- Status: Superseded by [ADR 0010](0010-public-repository.md)
- Date: 2026-12-19

## Context

The owner keeps the repository private. On GitHub's free plan, private repositories can't use branch protection or rulesets, so GitHub itself can't require the `quality-gate` check before a merge, and auto-merge isn't available. CodeQL code scanning only runs on public repositories on the Free and Pro plans, and GitHub secret scanning push protection isn't included for private repositories on the free plan. Private repositories also get a limited monthly allowance of GitHub Actions minutes.

## Decision

- Claude merges a PR itself, by squash merge, only after the `quality-gate`, `frozen-gates` and `commit-messages` checks on its latest commit have passed. This rule lives in `CLAUDE.md` and `scripts/merge_pr.sh`; nothing on GitHub enforces it.
- `merge-alarm.yml` checks every commit that lands on `main` (`scripts/check_merge.sh`). It turns `main` red when the commit has no PR, when its PR's checks hadn't passed, or when it isn't exactly what they tested.
- Every .NET security analyzer rule (`AnalysisModeSecurity=All`) stands in for CodeQL on the C# code. TypeScript relies on ESLint's strict type-checked rules.
- The gitleaks scan in `quality-gate` stands in for push protection.
- CI jobs run only on pull requests, pushes to `main`, a weekly schedule and manual runs, to stay within the free minutes.

## Consequences

The gate depends on agents following the merge rule. Each PR's check history stays visible on GitHub, and the alarm reports a bad merge within about a minute, but only after it has landed. Someone who pushes straight to `main` could also remove the alarm. If the repository becomes public or moves to a paid plan, add a branch ruleset requiring `quality-gate`, `frozen-gates` and `commit-messages`. Keep merging with the script even then, because a ruleset goes by a check's name and a PR can add its own check called `frozen-gates`. If it becomes public, also add CodeQL.
