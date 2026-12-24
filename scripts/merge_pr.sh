#!/usr/bin/env bash
# Squash merges a pull request into main, but only the exact commit that was reviewed and tested, and only while
# its branch contains all of main, so what the checks tested is what lands. See "Merging" in CLAUDE.md.
# Usage: scripts/merge_pr.sh <pull-request-number> <reviewed-commit-sha> [--fixes-main, only for the PR that turns a red main green]
set -euo pipefail

number=$1
commit=$2
repo='repos/{owner}/{repo}' # gh fills in the repository

fail() { echo "Not merged: $1" >&2; exit 1; }

# The runs themselves, not checks by name: a workflow on any branch can add a check called quality-gate.
# Two runs can start in the same second. One still running counts first, then the one that finished last.
for workflow in "ci pull_request" "commit-messages pull_request" "frozen-gates pull_request_target"; do
  read -r name event <<<"$workflow"
  passed=$(gh api "$repo/actions/workflows/$name.yml/runs?head_sha=$commit&event=$event&per_page=100" --jq '.workflow_runs | max_by([.created_at, .conclusion == null, .updated_at]).conclusion')
  [[ $passed == success ]] || fail "$name.yml hasn't passed on $commit."
done
[[ $(gh api "$repo/compare/main...$commit" --jq .behind_by) == 0 ]] || fail "the branch is behind main. Merge main into it and wait for the checks."
for check in quality-gate merge-alarm; do
  main_result=$(gh api "$repo/commits/main/check-runs?check_name=$check&filter=latest" --jq '.check_runs | max_by(.id).conclusion')
  [[ ${3:-} == --fixes-main || -z $main_result || $main_result == success ]] || fail "main is red ($check). Fix main before merging anything else."
done

# GitHub refuses the merge if the PR's latest commit is no longer this one, or if the PR is a draft.
title=$(gh api "$repo/pulls/$number" --jq .title)
gh api --method PUT "$repo/pulls/$number/merge" -f merge_method=squash -f sha="$commit" -f commit_title="$title (#$number)" --jq .sha
