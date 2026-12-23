#!/usr/bin/env bash
# Squash merges a pull request into main, but only the exact commit that was reviewed and tested, and only while
# its branch contains all of main, so what the checks tested is what lands. See "Merging" in CLAUDE.md.
# Usage: scripts/merge_pr.sh <pull-request-number> <reviewed-commit-sha> [--fixes-main, only for the PR that turns a red main green]
set -euo pipefail

number=$1
commit=$2
repo='repos/{owner}/{repo}' # gh fills in the repository

fail() { echo "Not merged: $1" >&2; exit 1; }

# Prints the result of a commit's latest run of a check, or nothing when it hasn't finished or never ran.
result() { gh api "$repo/commits/$1/check-runs?check_name=$2&filter=latest" --jq '.check_runs | max_by(.id).conclusion'; }

for check in quality-gate commit-messages; do
  [[ $(result "$commit" "$check") == success ]] || fail "$check hasn't passed on $commit."
done
# Only runs of main's copy count (pull_request_target). A PR could add its own check with the same name.
frozen_gates=$(gh api "$repo/actions/workflows/frozen-gates.yml/runs?head_sha=$commit&event=pull_request_target&per_page=100" --jq '.workflow_runs | max_by(.id).conclusion')
[[ $frozen_gates == success ]] || fail "frozen-gates hasn't passed on $commit."
[[ $(gh api "$repo/compare/main...$commit" --jq .behind_by) == 0 ]] || fail "the branch is behind main. Merge main into it and wait for the checks."
for check in quality-gate merge-alarm; do
  main_result=$(result main "$check")
  [[ ${3:-} == --fixes-main || -z $main_result || $main_result == success ]] || fail "main is red ($check). Fix main before merging anything else."
done

# GitHub refuses the merge if the PR's latest commit is no longer this one, or if the PR is a draft.
title=$(gh api "$repo/pulls/$number" --jq .title)
gh api --method PUT "$repo/pulls/$number/merge" -f merge_method=squash -f sha="$commit" -f commit_title="$title (#$number)" --jq .sha
