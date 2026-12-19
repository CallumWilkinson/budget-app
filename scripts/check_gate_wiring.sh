#!/usr/bin/env bash
# Fails if gate wiring that lives in otherwise editable files (package versions, npm scripts) is removed.
# Those files change often (Dependabot), so they aren't frozen wholesale; these lines are.
set -euo pipefail
cd "$(dirname "$0")/.."

fail=0
require() { # file, fixed string, description
  grep -qF -- "$2" "$1" || { echo "::error::$1 no longer contains $3: $2"; fail=1; }
}

require Directory.Packages.props '<GlobalPackageReference Include="Meziantou.Analyzer"' "the Meziantou analyzer"
require Directory.Packages.props '<GlobalPackageReference Include="Roslynator.Analyzers"' "the Roslynator analyzers"
require web/package.json '"lint": "eslint . --max-warnings 0"' "the zero-warning ESLint script"
require web/package.json '"typecheck": "tsc -b"' "the TypeScript check script"
require web/package.json '"test": "vitest run"' "the Vitest script"
require web/package.json '"format:check": "prettier --check ."' "the Prettier check script"
require web/package.json '"depcruise": "depcruise src e2e --config .dependency-cruiser.cjs"' "the dependency-cruiser script"
require web/package.json '"knip": "knip"' "the Knip script"
require web/package.json '"mutation": "stryker run"' "the StrykerJS script"
require web/package.json '"e2e": "playwright test"' "the Playwright script"
[[ ! -e web/knip.json && ! -e web/knip.jsonc && ! -e web/.knip.json ]] || { echo "::error::Knip config files need Callum's approval (gates-approved) and an update to this check."; fail=1; }
node -e 'process.exit(require("./web/package.json").knip ? 1 : 0)' || { echo "::error::web/package.json must not configure Knip."; fail=1; }

[[ $fail -eq 0 ]] && echo "Gate wiring intact."
exit "$fail"
