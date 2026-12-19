#!/usr/bin/env python3
"""Fails when a test breaks the project's test conventions (see CLAUDE.md).

C# tests ([Fact]/[Theory]):
  - named Given_Context_When_Action_Then_ExpectedBehaviour
  - contain // Given, // When and // Then comments
  - make exactly one Awesome Assertions assertion (one .Should() call) and no xUnit Assert calls
  - are never skipped (Skip =)
TypeScript tests (it/test in *.test.ts(x) and e2e/*.spec.ts):
  - titled "Given ..., When ..., Then ..."
  - make exactly one expect() assertion
  - are never skipped or focused (.skip, .fixme, .only)
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
CS_NAME = re.compile(r"^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$")
CS_TEST = re.compile(r"\[(?:Fact|Theory)\b[^\n]*\n(?:\s*\[[^\n]*\n)*\s*public\s+(?:async\s+)?[\w<>]+\s+(\w+)\s*\(")
TS_TEST = re.compile(r"\b(?:it|test)\(\s*(['\"`])(.*?)\1", re.S)
TS_SKIP = re.compile(r"\b(?:it|test|describe)\.(?:skip|fixme|only|todo)\b")
CS_SKIP = re.compile(r"\[(?:Fact|Theory)\s*\([^)]*\bSkip\s*=")
TS_TITLE = re.compile(r"^Given .+, When .+, Then .+$")


def body_after(text: str, index: int) -> str:
    """Returns the brace-delimited block that starts at or after index."""
    start = text.index("{", index)
    depth = 0
    for position in range(start, len(text)):
        depth += {"{": 1, "}": -1}.get(text[position], 0)
        if depth == 0:
            return text[start : position + 1]
    raise ValueError("Unbalanced braces")


def check_csharp(path: pathlib.Path) -> list[str]:
    text = path.read_text(encoding="utf-8")
    problems = [f"{path.relative_to(ROOT)}: skipped test (Skip =) is not allowed" for _ in CS_SKIP.finditer(text)]
    for match in CS_TEST.finditer(text):
        name = match.group(1)
        where = f"{path.relative_to(ROOT)}: {name}"
        body = body_after(text, match.end())
        if not CS_NAME.match(name):
            problems.append(f"{where}: name must be Given_Context_When_Action_Then_ExpectedBehaviour")
        for section in ("// Given", "// When", "// Then"):
            if section not in body:
                problems.append(f"{where}: missing '{section}' comment")
        assertions = body.count(".Should()")
        if assertions != 1:
            problems.append(f"{where}: has {assertions} .Should() assertions, expected exactly 1")
        if re.search(r"\bAssert\.", body):
            problems.append(f"{where}: uses xUnit Assert; use one Awesome Assertions .Should() instead")
    return problems


def check_typescript(path: pathlib.Path) -> list[str]:
    text = path.read_text(encoding="utf-8")
    problems = [f"{path.relative_to(ROOT)}: '{m.group(0)}' is not allowed" for m in TS_SKIP.finditer(text)]
    for match in TS_TEST.finditer(text):
        title = match.group(2)
        where = f"{path.relative_to(ROOT)}: '{title}'"
        body = body_after(text, text.index("=>", match.end()))
        if not TS_TITLE.match(title):
            problems.append(f"{where}: title must read 'Given ..., When ..., Then ...'")
        assertions = len(re.findall(r"\bexpect\(", body))
        if assertions != 1:
            problems.append(f"{where}: has {assertions} expect() assertions, expected exactly 1")
    return problems


def main() -> int:
    cs_files = sorted(
        f for f in (ROOT / "tests").rglob("*.cs") if not {"bin", "obj"} & set(f.relative_to(ROOT).parts)
    )
    ts_files = sorted(
        [*(ROOT / "web" / "src").rglob("*.test.ts*"), *(ROOT / "web" / "e2e").rglob("*.spec.ts")]
    )
    problems = [p for f in cs_files for p in check_csharp(f)] + [p for f in ts_files for p in check_typescript(f)]
    for problem in problems:
        print(f"::error::{problem}")
    print(f"Checked {len(cs_files)} C# and {len(ts_files)} TypeScript test files: {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
