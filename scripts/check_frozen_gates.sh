#!/usr/bin/env bash
# Fails when a pull request changes a frozen quality-gate file without Callum's approval,
# shown by the "gates-approved" label, which only Callum applies (see CLAUDE.md).
# Usage: scripts/check_frozen_gates.sh <base-ref> <labels>
set -euo pipefail

base_ref=$1
labels=$2

frozen='^(scripts/|\.github/|Directory\.Build\.props$|\.editorconfig$|global\.json$|tests/Directory\.Build\.props$|tests/BudgetLedger\.(Domain|Application)\.Tests/[^/]*\.csproj$|tests/.*/stryker-config\.json$|web/eslint\.config\.js$|web/tsconfig.*\.json$|web/\.prettierrc\.json$|web/playwright\.config\.ts$|web/vite\.config\.ts$|web/stryker\.config\.mjs$|web/\.dependency-cruiser\.cjs$)'

changed=$(git diff --name-only "$base_ref"...HEAD | grep -E "$frozen" || true)

if [[ -z $changed ]]; then
  echo "No frozen quality-gate files changed."
elif grep -qw "gates-approved" <<<"$labels"; then
  printf 'Frozen files changed, approved by the gates-approved label:\n%s\n' "$changed"
else
  printf '::error::These frozen quality-gate files changed without the gates-approved label:\n%s\n' "$changed"
  exit 1
fi
