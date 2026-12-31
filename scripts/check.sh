#!/usr/bin/env bash
# The single source of truth for quality gates. CI runs exactly these steps, plus CodeQL.
# Quality gates are frozen after Milestone 0: never weaken them without Callum's approval.
#
# Usage: scripts/check.sh [all|conventions|secrets|workflows|backend|mutation|frontend|web-mutation|e2e|windows]...
# "all" leaves out windows, which only runs on Windows (in Git Bash). CI runs it there.
# Needs: .NET SDK (see global.json), Node 22, Python 3, Docker (integration and e2e tests).
set -euo pipefail

cd "$(dirname "$0")/.."

step() { printf '\n\033[1;34m==> %s\033[0m\n' "$*"; }

conventions() {
  step "Test conventions (BDD names, Given/When/Then, one assertion per test), gate wiring, opt-outs and wording"
  python3 -m unittest discover --start-directory scripts # the checkers' own examples
  python3 scripts/check_test_conventions.py
  scripts/check_gate_wiring.sh
  python3 scripts/check_project_files.py
  python3 scripts/check_escape_hatches.py
  scripts/check_wording.sh
}

secrets() {
  step "Secret scan of every commit (gitleaks)"
  # gitleaks exits 0 when it can't read the history, so a shallow clone, an error or zero commits must fail here.
  [[ $(git rev-parse --is-shallow-repository) == false ]] || { echo "::error::The secret scan needs the full git history, but this clone is shallow."; return 1; }
  local log
  log=$(docker run --rm -v "$PWD:/repo" zricethezav/gitleaks:v8.30.1@sha256:c00b6bd0aeb3071cbcb79009cb16a60dd9e0a7c60e2be9ab65d25e6bc8abbb7f git /repo --redact --verbose --no-color 2>&1) || { echo "$log"; return 1; }
  echo "$log"
  if grep -q ' ERR ' <<<"$log" || ! grep -qE ' [1-9][0-9]* commits scanned' <<<"$log"; then
    echo "::error::The secret scan did not read the git history, so it proves nothing."
    return 1
  fi
}

workflows() {
  step "GitHub workflows: mistakes (actionlint) and unsafe settings (zizmor)"
  docker run --rm -v "$PWD:/repo" --workdir /repo rhysd/actionlint:1.7.12@sha256:b1934ee5f1c509618f2508e6eb47ee0d3520686341fec936f3b79331f9315667
  python3 -m venv artifacts/zizmor
  artifacts/zizmor/bin/pip install --quiet --disable-pip-version-check --require-hashes --requirement scripts/zizmor-requirements.txt
  artifacts/zizmor/bin/zizmor --offline --no-progress --strict-collection --no-config .
}

backend() {
  step "Restore (NuGet audit fails on any vulnerable package)"
  dotnet restore BudgetLedger.slnx
  dotnet tool restore

  step "Formatting and code style"
  dotnet format BudgetLedger.slnx --verify-no-changes --no-restore

  step "Build (warnings are errors, analyzers on)"
  dotnet build BudgetLedger.slnx --configuration Release --no-restore

  # TreatNoTestsAsError: a test project that runs no tests fails instead of passing.
  step "Unit, architecture and integration tests"
  dotnet test BudgetLedger.slnx --configuration Release --no-build -- RunConfiguration.TreatNoTestsAsError=true

  step "Coverage: 90% line and branch on Domain and Application"
  # One project at a time: coverlet loses hit files when instrumented test runs overlap.
  for project in tests/BudgetLedger.Domain.Tests tests/BudgetLedger.Application.Tests; do
    dotnet test "$project" --configuration Release --no-build -p:CollectCoverage=true -- RunConfiguration.TreatNoTestsAsError=true
  done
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

  step "Web: dependency rules (dependency-cruiser) and unused files, exports and packages (Knip)"
  (cd web && npm run depcruise && npm run knip)

  step "Web: vulnerable npm packages"
  (cd web && npm audit)
}

web_mutation() {
  step "Install web dependencies"
  (cd web && npm ci)

  # CI splits this between machines with WEB_MUTATION_PART (see web/stryker.config.mjs).
  step "Web: mutation testing (StrykerJS, break below 80%), part ${WEB_MUTATION_PART:-0/1}"
  (cd web && npm run mutation)
}

scan_images() {
  step "Container images: known vulnerabilities that already have a fix (Trivy, high and critical)"
  local service
  mkdir -p artifacts
  # Exported with docker save, so the scanner never gets access to the Docker daemon.
  # Each step returns on failure itself, because bash ignores "set -e" inside an if condition (see e2e).
  for service in api web; do
    docker save "sha256:$(docker compose images --quiet "$service")" --output "artifacts/$service-image.tar" || return 1
    docker run --rm -v "$PWD/artifacts:/images:ro" -v trivy-cache:/root/.cache aquasec/trivy:0.77.0@sha256:6c905f47039ccead7e05e9c452b9a880e02d5a410d7eb6b70fa71fd9f7f54a36 \
      image --input "/images/$service-image.tar" --scanners vuln --severity HIGH,CRITICAL --ignore-unfixed --exit-code 1 --no-progress --skip-version-check --disable-telemetry || return 1
    rm "artifacts/$service-image.tar"
  done
}

e2e() {
  step "Install web dependencies and Playwright's Chromium"
  (cd web && npm ci)
  # Skipped when a local Chromium is supplied (see web/playwright.config.ts).
  [[ -n ${PLAYWRIGHT_CHROMIUM_EXECUTABLE:-} ]] || (cd web && npx playwright install --with-deps chromium)

  step "Build the browser edition, which needs no server"
  scripts/build_browser.sh

  step "End-to-end: Playwright at a phone viewport against the Docker Compose stack and the browser edition"
  if docker compose up --detach --build --wait && scan_images && (cd web && npx playwright test); then
    docker compose down --volumes
  else
    docker compose logs --no-color
    docker compose down --volumes
    return 1
  fi
}

windows() {
  step "Install web dependencies"
  (cd web && npm ci)

  step "Build the Windows app"
  scripts/build_browser.sh
  scripts/build_windows.sh

  step "End-to-end: Playwright uses the real Windows app"
  (cd web && npx playwright test --project windows)

  step "Package it for the Microsoft Store"
  scripts/pack_windows.sh
}

suites=("$@")
[[ ${#suites[@]} -eq 0 || ${suites[0]} == all ]] && suites=(conventions secrets workflows backend mutation frontend web-mutation e2e)

for suite in "${suites[@]}"; do
  case "$suite" in
    conventions | secrets | workflows | backend | mutation | frontend | web-mutation | e2e | windows) "${suite//-/_}" ;;
    *) echo "Unknown suite: $suite" >&2; exit 2 ;;
  esac
done

step "All requested checks passed: ${suites[*]}"
