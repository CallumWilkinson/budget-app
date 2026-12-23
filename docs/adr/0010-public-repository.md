# 10. Public repository, locked main and CodeQL

- Status: Accepted
- Date: 2026-12-24
- Supersedes: [ADR 0005](0005-private-repository-on-free-plan.md)

## Context

Callum made the repository public on 2026-12-24, so that employers can see it. On GitHub's free plan that makes rulesets, CodeQL, secret scanning with push protection and unlimited standard Actions minutes available. It also lets anyone read everything and comment.

## Decision

- A ruleset on `main`, with nobody allowed to bypass it, requires a PR whose branch contains all of main and whose `quality-gate`, `frozen-gates` and `commit-messages` checks passed. It also blocks force pushes and deletion.
- The ruleset adds to the merge rule and doesn't replace it. It would also accept a merge or rebase, or a merge while main is red. Claude still merges only with `scripts/merge_pr.sh`, and `merge-alarm.yml` still checks what landed. The ruleset goes by a check's name, and a PR can add its own check called `frozen-gates`; the scripts read only the runs that used main's copy.
- CodeQL runs in CI on the C#, TypeScript, Python and workflow files with the `security-extended` queries. Any finding fails `quality-gate`. It follows data across the code, for example from a request into a query, which the .NET analyzers can't do from one project to another.
- It is a job in `ci.yml` instead of GitHub's default setup, so that a change to it needs approval like any other gate, and so that a finding blocks a merge without another setting. The C# is really built, because the scan without a build couldn't resolve all the types.
- GitHub's secret scanning and push protection are on, next to gitleaks.
- Only collaborators can open PRs. An Actions policy allows `pull_request_target` for `frozen-gates.yml` alone, because GitHub blocks that trigger on public repositories by default.

## Consequences

CodeQL isn't part of `scripts/check.sh`, because it is a large download, so a finding first shows up on the PR. A false alarm can only be silenced in a frozen file, with Callum's approval. The settings on GitHub aren't in the repository; [repository-settings.md](../repository-settings.md) records them.
