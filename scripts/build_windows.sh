#!/usr/bin/env bash
# Builds the Windows app in artifacts/windows: the program, and the browser edition's pages next to it.
# Run scripts/build_browser.sh first. Works on any system, but the app only runs on Windows.
set -euo pipefail

cd "$(dirname "$0")/.."

app="$PWD/artifacts/windows"
rm -rf "$app"

# Self-contained, so that nobody has to install .NET.
dotnet publish src/BudgetLedger.Windows --configuration Release --runtime win-x64 --self-contained --output "$app"
cp src/BudgetLedger.Windows/Package/* "$app"
cp -r artifacts/browser "$app/pages"
rm "$app/pages/offline.js" "$app/pages/files.js" # the app's files are already on the computer
