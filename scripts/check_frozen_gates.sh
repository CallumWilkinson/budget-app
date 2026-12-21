#!/usr/bin/env bash
# Fails when a pull request changes a frozen quality-gate file without Callum's approval,
# shown by the "gates-approved" label, which only Callum applies (see CLAUDE.md).
# Usage: scripts/check_frozen_gates.sh <base-ref> <approved: true|false> [head-ref, default HEAD]
# CI runs it twice: from the PR's copy (ci.yml) and from main's copy (frozen-gates.yml), so a PR that
# edits this file or its list can't switch the check off.
set -euo pipefail

base_ref=$1
approved=$2
head_ref=${3:-HEAD}

frozen='^(scripts/|\.github/|Directory\.Build\.props$|\.editorconfig$|global\.json$|tests/Directory\.Build\.props$|tests/BudgetLedger\.(Domain|Application)\.Tests/[^/]*\.csproj$|tests/.*/stryker-config\.json$|web/eslint\.config\.js$|web/tsconfig.*\.json$|web/\.prettierrc\.json$|web/playwright\.config\.ts$|web/vite\.config\.ts$|web/stryker\.config\.mjs$|web/\.dependency-cruiser\.cjs$)'

# --no-renames lists a renamed file under its old path too, so moving a frozen file away is caught.
# -z stops git quoting unusual paths, which would hide them from the patterns. A git error stops the script.
all_changed=$(git diff -z --name-only --no-renames "$base_ref...$head_ref" | tr '\0' '\n')
changed=$(grep -E "$frozen" <<<"$all_changed" || true)

if [[ -z $changed ]]; then
  echo "No frozen quality-gate files changed."
elif [[ $approved == true ]]; then
  printf 'Frozen files changed, approved by the gates-approved label:\n%s\n' "$changed"
else
  printf '::error::These frozen quality-gate files changed without the gates-approved label:\n%s\n' "$changed"
  exit 1
fi
