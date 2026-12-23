#!/usr/bin/env python3
"""Fails when code opts itself out of a quality gate.

Each pattern below switches a gate off for the code it marks: coverage, mutation testing, the
analyzers, the TypeScript compiler, Knip or the secret scan. ESLint's own disable comments are
refused by noInlineConfig in web/eslint.config.js. Using any of these needs Callum's approval.
"""
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
SELF = pathlib.Path(__file__).resolve().relative_to(ROOT).as_posix()

ANY_FILE = [
    (re.compile(r"gitleaks:allow"), "hides a line from the secret scan"),
]
CSHARP = [
    (re.compile(r"ExcludeFrom\w*Coverage"), "excludes code from coverage"),
    (re.compile(r"GeneratedCode|CompilerGenerated"), "marks code as generated, so analyzers and coverage skip it"),
    (re.compile(r"<\s*auto-?generated", re.I), "marks the file as generated, so analyzers skip it"),
    (re.compile(r"SuppressMessage"), "suppresses an analyzer rule"),
    (re.compile(r"#\s*pragma\s+warning\s+disable"), "suppresses compiler or analyzer warnings"),
    (re.compile(r"#\s*nullable\s+disable"), "turns off nullable checks"),
    (re.compile(r"Stryker\s+disable", re.I), "turns off mutation testing"),
]
TYPESCRIPT = [
    (re.compile(r"@ts-(ignore|nocheck|expect-error)"), "silences the TypeScript compiler"),
    (re.compile(r"Stryker\s+disable", re.I), "turns off mutation testing"),
    (re.compile(r"\b(istanbul|c8|v8)\s+ignore\b"), "excludes code from coverage"),
    (re.compile(r"@(public|beta|alias)\b"), "hides an unused export from Knip"),
]
# The compiler treats .cs files with these names as generated and skips analyzers on them. CodeQL skips minified files.
GENERATED_NAME = re.compile(r"([.-]min\.[cm]?js$)|(\.(g|g\.i|designer|generated)\.cs$)|(^|/)TemporaryGeneratedFile_[^/]*$", re.I)


def rules_for(name: str) -> list[tuple[re.Pattern[str], str]]:
    if name.endswith(".cs"):
        return ANY_FILE + CSHARP
    if name.startswith("web/") and re.search(r"\.[cm]?[jt]sx?$", name):
        return ANY_FILE + TYPESCRIPT
    return ANY_FILE


def main() -> int:
    listing = subprocess.run(["git", "ls-files", "-z"], cwd=ROOT, capture_output=True, text=True, check=True).stdout
    tracked = [name for name in listing.split("\0") if name]
    problems = [f"{name}: this file name marks it as generated, so security or code analysis skips it" for name in tracked if GENERATED_NAME.search(name)]
    for name in tracked:
        if name == SELF:
            continue
        try:
            lines = (ROOT / name).read_text(encoding="utf-8").splitlines()
        except (UnicodeDecodeError, IsADirectoryError):
            continue
        rules = rules_for(name)
        problems += [
            f"{name}:{number}: '{match.group(0)}' {reason}"
            for number, line in enumerate(lines, start=1)
            for pattern, reason in rules
            if (match := pattern.search(line))
        ]
    for problem in problems:
        print(f"::error::{problem}; gate opt-outs need Callum's approval (see CLAUDE.md)")
    print(f"Checked {len(tracked)} files for gate opt-outs: {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
