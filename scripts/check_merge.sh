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
for check in quality-gate commit-messages; do
  result=$(gh api "$repo/commits/$head/check-runs?check_name=$check&filter=all&per_page=100" \
    --jq "[.check_runs[] | select(.started_at <= \"$merged_at\")] | max_by(.id) | select(.completed_at <= \"$merged_at\").conclusion")
  [[ $result == success ]] || fail "$commit was merged although $check hadn't passed (result: ${result:-none})."
done
# Only runs of main's copy count (pull_request_target). A PR could add its own check with the same name.
frozen_gates=$(gh api "$repo/actions/workflows/frozen-gates.yml/runs?head_sha=$head&event=pull_request_target&per_page=100" \
  --jq "[.workflow_runs[] | select(.created_at <= \"$merged_at\")] | max_by(.id) | select(.updated_at <= \"$merged_at\").conclusion")
[[ $frozen_gates == success ]] || fail "$commit was merged although frozen-gates hadn't passed (result: ${frozen_gates:-none})."

landed=$(files "$commit")
tested=$(files "$head")
[[ $landed == "$tested" ]] || fail "$commit isn't what the checks tested, because its branch was behind main."
echo "$commit is exactly what the pull request's checks passed."
