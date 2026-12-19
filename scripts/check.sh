#!/usr/bin/env bash
# The single source of truth for quality gates.
#
# Usage: scripts/check.sh [all|backend]...
# Needs: .NET SDK (see global.json).
set -euo pipefail

cd "$(dirname "$0")/.."

step() { printf '\n\033[1;34m==> %s\033[0m\n' "$*"; }

backend() {
  step "Restore"
  dotnet restore BudgetLedger.slnx

  step "Formatting and code style"
  dotnet format BudgetLedger.slnx --verify-no-changes --no-restore

  step "Build (warnings are errors, analyzers on)"
  dotnet build BudgetLedger.slnx --configuration Release --no-restore

  step "Tests"
  dotnet test BudgetLedger.slnx --configuration Release --no-build
}

suites=("$@")
[[ ${#suites[@]} -eq 0 || ${suites[0]} == all ]] && suites=(backend)

for suite in "${suites[@]}"; do
  case "$suite" in
    backend) "$suite" ;;
    *) echo "Unknown suite: $suite" >&2; exit 2 ;;
  esac
done

step "All requested checks passed: ${suites[*]}"
