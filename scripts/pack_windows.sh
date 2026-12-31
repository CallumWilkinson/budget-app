#!/usr/bin/env bash
# Puts the Windows app from scripts/build_windows.sh in artifacts/BudgetLedger.msix, for the Microsoft Store, which signs it.
# Needs Windows with the Windows SDK.
set -euo pipefail

cd "$(dirname "$0")/.."

kits=("/c/Program Files (x86)/Windows Kits/10/bin/"*/x64/makeappx.exe)
# Git Bash would otherwise change /d and /p into folders.
MSYS_NO_PATHCONV=1 "${kits[-1]}" pack /o /q /d artifacts/windows /p artifacts/BudgetLedger.msix
