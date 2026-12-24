#!/usr/bin/env bash
# Fails when a pull request changes a frozen quality-gate file without Callum's approval,
# shown by the "gates-approved" label (see CLAUDE.md). check_approval.py decides whether the label counts.
# Usage: scripts/check_frozen_gates.sh <base-ref> <approved: true|false> [head-ref, default HEAD]
# frozen-gates.yml runs main's copy, so a PR that edits this file or its list can't switch the check off.
set -euo pipefail

base_ref=$1
approved=$2
head_ref=${3:-HEAD}

# Matched case-insensitively against every changed path, old and new.
frozen_patterns=(
  '^scripts/'
  '^\.github/'
  '(^|/)CLAUDE(\.local)?\.md$'           # agents' rulebook, including the merge rule
  '(^|/)\.claude/'                       # agent skills and settings
  '^docs/spec\.md$'                      # what Callum approved
  '^tests/BudgetLedger\.Architecture\.Tests/' # the layer rules are a gate, not a feature's tests
  '^global\.json$'
  '\.slnx?$'                             # dropping a test project from the solution skips its tests
  '^\.config/dotnet-tools\.json$'        # Stryker.NET version
  '(^|/)Directory\.(Build|Solution)\.(props|targets|rsp)$'
  '(^|/)\.editorconfig$'
  '\.globalconfig$'
  '\.ruleset$'
  '(^|/)nuget\.config$'
  '^tests/BudgetLedger\.(Domain|Application)\.Tests/[^/]*\.csproj$' # coverage thresholds
  '(^|/)stryker-config\.(json|ya?ml)$'
  '(^|/)\.gitleaks(ignore|\.toml)$'
  '(^|/)\.git(ignore|attributes)$'        # can hide a file from the secret scan, Knip and Prettier
  '(^|/)\.npmrc$'                        # could lower npm audit's level
  '(^|/)eslint\.config\.'
  '(^|/)tsconfig[^/]*\.json$'
  '(^|/)(\.prettier|prettier\.config\.)'
  '^web/playwright\.config\.'
  '^web/vite(st)?\.'
  '^web/stryker\.conf'
  '^web/\.dependency-cruiser\.'
  '^web/\.?knip'
)
frozen=$(IFS='|'; echo "${frozen_patterns[*]}")

# --no-renames lists a renamed file under its old path too, so moving a frozen file away is caught.
# -z stops git quoting unusual paths, which would hide them from the patterns. A git error stops the script.
all_changed=$(git diff -z --name-only --no-renames "$base_ref...$head_ref" | tr '\0' '\n')
changed=$(grep -iE "$frozen" <<<"$all_changed" || true)

if [[ -z $changed ]]; then
  echo "No frozen quality-gate files changed."
elif [[ $approved == true ]]; then
  printf 'Frozen files changed, approved by the gates-approved label:\n%s\n' "$changed"
else
  printf '::error::These frozen quality-gate files changed without approval. Callum has to add the gates-approved label on github.com, and add it again after any later push:\n%s\n' "$changed"
  exit 1
fi
