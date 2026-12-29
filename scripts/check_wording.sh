#!/usr/bin/env bash
# Fails when a file uses the wrong words for Callum's background: he is a self-taught developer (CLAUDE.md, "The owner").
# It looks for single words, so that a line break can't hide them. A loan of that kind is a bill, so it may stay when it is on one line.
set -euo pipefail

cd "$(dirname "$0")/.."

# The brackets stop the pattern matching itself.
found=0
git grep --untracked -niP "s[t]udent(?!'?s?'?[ _-]?loan)|u[n]dergrad" || found=$?

case $found in
  0) echo "::error::Reword the lines above. Callum is a self-taught developer."; exit 1 ;;
  1) echo "The wording about Callum is right." ;;
  *) echo "::error::The wording check could not run. Git says why above."; exit "$found" ;;
esac
