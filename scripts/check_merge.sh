#!/usr/bin/env bash
# Fails when a commit on main isn't exactly what a pull request's checks tested and passed.
# merge-alarm.yml runs this after every push to main, in case a commit gets past GitHub's lock on main (ADR 0010).
# Usage: scripts/check_merge.sh <commit-on-main>
set -euo pipefail

commit=$1
repo='repos/{owner}/{repo}' # gh fills in the repository

fail() { echo "::error::$1 See \"Merging\" in CLAUDE.md."; exit 1; }
files() { gh api "$repo/git/commits/$1" --jq .tree.sha; }

# GitHub takes a few seconds to link a new commit to its pull request.
for _ in {1..6}; do
  pull=$(gh api "$repo/commits/$commit/pulls" --jq ".[] | select(.merge_commit_sha == \"$commit\") | \"\(.head.sha) \(.merged_at)\"")
  [[ -z $pull ]] || break
  sleep 5
done
[[ -n $pull ]] || fail "$commit reached main without a pull request."
read -r head merged_at <<<"$pull"

# The latest runs at the time of the merge, because editing a merged pull request starts new ones.
# The runs themselves, not checks by name: a workflow on any branch can add a check called quality-gate.
# Two runs can start in the same second. GitHub then cancels one, so the one that finished last counts.
for workflow in "ci pull_request" "commit-messages pull_request" "frozen-gates pull_request_target"; do
  read -r name event <<<"$workflow"
  result=$(gh api "$repo/actions/workflows/$name.yml/runs?head_sha=$head&event=$event&per_page=100" \
    --jq "[.workflow_runs[] | select(.created_at <= \"$merged_at\")] | max_by([.created_at, .updated_at]) | select(.updated_at <= \"$merged_at\").conclusion")
  [[ $result == success ]] || fail "$commit was merged although $name.yml hadn't passed (result: ${result:-none})."
done

landed=$(files "$commit")
tested=$(files "$head")
[[ $landed == "$tested" ]] || fail "$commit isn't what the checks tested, because its branch was behind main."
echo "$commit is exactly what the pull request's checks passed."
