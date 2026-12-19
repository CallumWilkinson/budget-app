#!/usr/bin/env bash
# The single source of truth for quality gates. CI runs exactly these steps.
# Quality gates are frozen after Milestone 0: never weaken them without Callum's approval.
#
# Usage: scripts/check.sh [all|conventions|secrets|backend|mutation|frontend|e2e]...
# Needs: .NET SDK (see global.json), Node 22, Python 3, Docker (integration and e2e tests).
set -euo pipefail

cd "$(dirname "$0")/.."

step() { printf '\n\033[1;34m==> %s\033[0m\n' "$*"; }

conventions() {
  step "Test conventions (BDD names, Given/When/Then, one assertion per test)"
  python3 scripts/check_test_conventions.py
}

secrets() {
  step "Secret scan of every commit (gitleaks)"
  docker run --rm -v "$PWD:/repo" zricethezav/gitleaks:v8.30.1 git /repo --redact --verbose
}

backend() {
  step "Restore (NuGet audit fails on any vulnerable package)"
  dotnet restore BudgetLedger.slnx
  dotnet tool restore

  step "Formatting and code style"
  dotnet format BudgetLedger.slnx --verify-no-changes --no-restore

  step "Build (warnings are errors, analyzers on)"
  dotnet build BudgetLedger.slnx --configuration Release --no-restore

  step "Vulnerable packages, including transitive"
  local report
  report=$(dotnet list BudgetLedger.slnx package --vulnerable --include-transitive)
  echo "$report"
  if grep -q "has the following vulnerable packages" <<<"$report"; then
    echo "Vulnerable NuGet packages found." >&2
    return 1
  fi

  step "Unit, architecture and integration tests (90% line and branch coverage on Domain and Application)"
  dotnet test BudgetLedger.slnx --configuration Release --no-build \
    -p:CollectCoverage=true -p:CoverletOutput="$PWD/artifacts/coverage/"
}

mutation() {
  step "Mutation testing on Domain (Stryker.NET, break below 80%)"
  dotnet tool restore
  (cd tests/BudgetLedger.Domain.Tests && dotnet stryker --output "$PWD/../../artifacts/stryker")
}

frontend() {
  step "Install web dependencies"
  (cd web && npm ci)

  step "Web: Prettier, ESLint (zero warnings), TypeScript strict, Vitest, build"
  (cd web && npm run format:check && npm run lint && npm run typecheck && npm test && npm run build)

  step "Web: vulnerable npm packages"
  (cd web && npm audit)
}

e2e() {
  step "End-to-end: Playwright at a phone viewport against the Docker Compose stack"
  docker compose up --detach --build --wait
  trap 'docker compose down --volumes' RETURN
  (cd web && npx playwright test)
}

suites=("$@")
[[ ${#suites[@]} -eq 0 || ${suites[0]} == all ]] && suites=(conventions secrets backend mutation frontend e2e)

for suite in "${suites[@]}"; do
  case "$suite" in
    conventions | secrets | backend | mutation | frontend | e2e) "$suite" ;;
    *) echo "Unknown suite: $suite" >&2; exit 2 ;;
  esac
done

step "All requested checks passed: ${suites[*]}"
