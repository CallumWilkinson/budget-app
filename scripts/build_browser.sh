#!/usr/bin/env bash
# Builds the browser edition: plain files that need no server, in artifacts/browser.
# Needs the .NET SDK, and the web dependencies installed (npm ci in web/).
set -euo pipefail

cd "$(dirname "$0")/.."

site="$PWD/artifacts/browser"
rm -rf "$site" artifacts/engine

dotnet publish src/BudgetLedger.Browser --configuration Release --output artifacts/engine
# Relative addresses, because GitHub Pages serves the site from a folder.
(cd web && npx tsc -b && npx vite build --mode browser --base ./ --outDir "$site")
cp -r artifacts/engine/wwwroot/_framework src/BudgetLedger.Browser/offline.js "$site"
find "$site" \( -name '*.br' -o -name '*.gz' \) -delete

cd "$site"
version=$(find . -type f -print0 | sort -z | xargs -0 sha256sum | sha256sum | cut -c1-16)
files=$(find . -type f ! -name offline.js -printf '"%P",\n' | sort)
printf 'self.version = "%s";\nself.files = [\n".",\n%s\n];\n' "$version" "$files" >files.js
