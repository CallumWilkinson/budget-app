#!/usr/bin/env bash
# Fails unless a pull request's title and every commit in it follow Conventional Commits
# (https://www.conventionalcommits.org/en/v1.0.0/), for example "feat: add accounts" or
# "fix(api)!: reject negative amounts". A squash merge puts the PR title, or a lone commit's
# message, on main, so both are checked. Merge commits are skipped: the squash drops them.
# Usage: PR_TITLE="<title>" scripts/check_commit_messages.sh <base-ref> [head-ref, default HEAD]
set -euo pipefail

base_ref=$1
head_ref=${2:-HEAD}
: "${PR_TITLE:?set PR_TITLE to the pull request title}"

pattern='^(feat|fix|docs|style|refactor|perf|test|build|ci|chore|revert)(\([a-z0-9-]+\))?!?: [^ ]'
failed=0

check() {
  if ! grep -qE "$pattern" <<<"$2"; then
    printf '::error::%s does not follow Conventional Commits ("type(optional scope): description"): %s\n' "$1" "$2"
    failed=1
  fi
}

check "The PR title" "$PR_TITLE"
# A git error stops the script before any commit is checked.
commits=$(git log --no-merges --format='%h %s' "$base_ref..$head_ref")
while read -r sha subject; do
  [[ -n $sha ]] || continue # no commits in the range
  check "Commit $sha" "$subject"
done <<<"$commits"

if [[ $failed == 0 ]]; then
  echo "The PR title and every commit follow Conventional Commits."
fi
exit "$failed"
