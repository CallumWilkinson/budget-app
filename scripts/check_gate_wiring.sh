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
[[ ! -e web/knip.json && ! -e web/knip.jsonc && ! -e web/.knip.json ]] || { echo "::error::Knip config files need Callum's approval (gates-approved) and an update to this check."; fail=1; }

# web/package.json: the gate scripts must be exactly these (JSON keeps the last of duplicate keys, so
# read it with node rather than grep), no install or pre/post hook may run before them, and it must
# not configure Knip or Prettier (Prettier reads a "prettier" key before .prettierrc.json).
node - <<'NODE' || fail=1
const pkg = require("./web/package.json");
const scripts = pkg.scripts ?? {};
const required = {
  lint: "eslint . --max-warnings 0",
  typecheck: "tsc -b",
  test: "vitest run",
  "format:check": "prettier --check .",
  depcruise: "depcruise src e2e --config .dependency-cruiser.cjs",
  knip: "knip",
  mutation: "stryker run",
  e2e: "playwright test",
};
// npm ci runs these, and npm runs preX and postX around script X.
const lifecycle = ["preinstall", "install", "postinstall", "prepublish", "preprepare", "prepare", "postprepare", "dependencies"];
const errors = [
  ...Object.entries(required)
    .filter(([name, command]) => scripts[name] !== command)
    .map(([name, command]) => `script "${name}" must be: ${command}`),
  ...Object.keys(scripts)
    .filter((name) => lifecycle.includes(name) || ["pre", "post"].some((p) => name.startsWith(p) && name.slice(p.length) in scripts))
    .map((name) => `script "${name}" would run before or after the gates`),
  ...["knip", "prettier"].filter((key) => key in pkg).map((key) => `must not configure ${key}`),
];
errors.forEach((error) => console.log(`::error::web/package.json ${error}`));
process.exit(errors.length ? 1 : 0);
NODE

[[ $fail -eq 0 ]] && echo "Gate wiring intact."
exit "$fail"
