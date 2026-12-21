#!/usr/bin/env python3
"""Fails when a test breaks the project's test conventions (see CLAUDE.md).

C# tests ([Fact]/[Theory], whatever the method's modifiers, return type or layout):
  - named Given_Context_When_Action_Then_ExpectedBehaviour
  - contain // Given, // When and // Then comments
  - make exactly one Awesome Assertions assertion (one .Should() call) and no xUnit Assert calls
  - are never skipped (Skip =), and use no other test attribute (a subclass, an alias or a third-party one)
TypeScript tests (it/test in web/src/**/*.test.ts(x) and every Playwright test file in web/e2e):
  - titled with a string literal reading "Given ..., When ..., Then ..."
  - make exactly one expect() assertion
  - are never skipped, focused, inverted or parametrized (.skip, skip(), .fixme, .only, .todo, .fails,
    .fail, .skipIf, .runIf, .each, .for)
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
CS_NAME = re.compile(r"^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$")
# [Fact] or [Theory] in any spelling ([Xunit.Fact], [global::Xunit.Fact], [method: Fact], [FactAttribute]),
# alone or in a list such as [Trait("a", "b"), Fact].
CS_TEST = re.compile(
    r"(?<=[\[,])\s*(?:method\s*:\s*)?(?:global::)?(?:Xunit\.)?(?:Fact|Theory)(?:Attribute)?\s*(?=[\](,])"
)
# Other ways to make xUnit run a test: a subclass of FactAttribute or TheoryAttribute, an alias to one,
# or a third-party attribute such as [SkippableFact].
CS_OTHER_TEST_ATTRIBUTE = re.compile(
    r"[:=]\s*(?:global::)?(?:Xunit\.)?(?:Fact|Theory)Attribute\b"
    r"|[\[,]\s*(?:[\w:]+\.)?(?!(?:Fact|Theory)(?:Attribute)?\b)\w+(?:Fact|Theory)(?:Attribute)?\s*[\](,]"
)
CS_COMMENT = re.compile(r"//[^\n]*|/\*.*?\*/", re.S)
TS_CALL = re.compile(r"\b(?:it|test)(?:\.(?:concurrent|sequential))*\s*\(")
TS_TITLE_LITERAL = re.compile(r"\s*(['\"`])(.*?)\1", re.S)
TS_SKIP = re.compile(
    r"\b(?:it|test|describe|suite)\.(?:skip|fixme|only|todo|fails?|skipIf|runIf|each|for)\b"
    r"|(?<![\w$.])skip\s*\(|\b\w+\.skip\s*\("
)
CS_SKIP = re.compile(r"\bSkip\s*=(?!=)")  # on [Fact], [Theory] or [InlineData]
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


def without_comments(text: str) -> str:
    """Blanks out comments but keeps every offset, so an attribute named in a comment isn't read as a test."""
    return CS_COMMENT.sub(lambda match: re.sub(r"[^\n]", " ", match.group(0)), text)


def after_attributes(code: str, position: int) -> int:
    """Returns the index after the attribute list that position is inside and any lists that follow it."""
    depth = 1
    while True:
        for index in range(position, len(code)):
            depth += {"[": 1, "]": -1}.get(code[index], 0)
            if depth == 0:
                position = index + 1
                break
        else:
            raise ValueError("Unbalanced brackets")
        position = len(code) - len(code[position:].lstrip())
        if not code.startswith("[", position):
            return position
        position, depth = position + 1, 1


def method_name(signature: str) -> str:
    """Returns the method name: the identifier before the last top-level parameter list.

    The last one is used because a tuple return type such as Task<(int, int)> also has parentheses.
    """
    signature = re.sub(r"\[[^\]]*\]", " ", signature)  # further attributes
    close = signature.rindex(")")
    depth = 0
    for position in range(close, -1, -1):
        depth += {")": 1, "(": -1}.get(signature[position], 0)
        if depth == 0:
            return re.search(r"(\w+)\s*(?:<[^<>]*>)?\s*$", signature[:position]).group(1)
    raise ValueError("Unbalanced parentheses")


def check_csharp(path: pathlib.Path) -> list[str]:
    text = path.read_text(encoding="utf-8")
    code = without_comments(text)
    problems = [f"{path.relative_to(ROOT)}: skipped test (Skip =) is not allowed" for _ in CS_SKIP.finditer(code)]
    problems += [
        f"{path.relative_to(ROOT)}: '{m.group(0).strip()}' is not allowed; mark tests with [Fact] or [Theory]"
        for m in CS_OTHER_TEST_ATTRIBUTE.finditer(code)
    ]
    for match in CS_TEST.finditer(code):
        try:
            signature_start = after_attributes(code, match.end())
            body_start = re.compile(r"\{|=>").search(code, signature_start).start()
            name = method_name(code[signature_start:body_start])
        except (AttributeError, ValueError):
            line = code.count("\n", 0, match.start()) + 1
            problems.append(f"{path.relative_to(ROOT)}:{line}: can't read the test method after this attribute")
            continue
        where = f"{path.relative_to(ROOT)}: {name}"
        if code.startswith("=>", body_start):
            problems.append(f"{where}: test must have a block body with Given/When/Then comments")
            continue
        body = body_after(text, body_start)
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
    for call in TS_CALL.finditer(text):
        line = text.count("\n", 0, call.start()) + 1
        match = TS_TITLE_LITERAL.match(text, call.end())
        body_start = re.compile(r"=>|\bfunction\b").search(text, call.end())
        if not match or not body_start:
            problems.append(f"{path.relative_to(ROOT)}:{line}: a test needs a string literal title and a function body")
            continue
        title = match.group(2)
        where = f"{path.relative_to(ROOT)}: '{title}'"
        body = body_after(text, body_start.end())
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
        [
            *(ROOT / "web" / "src").rglob("*.test.ts*"),
            *(f for f in (ROOT / "web" / "e2e").rglob("*") if re.search(r"\.(spec|test)\.[cm]?[jt]sx?$", f.name)),
        ]
    )
    problems = []
    for file in cs_files + ts_files:
        try:
            problems += check_csharp(file) if file.suffix == ".cs" else check_typescript(file)
        except ValueError as error:  # unbalanced braces or brackets
            problems.append(f"{file.relative_to(ROOT)}: can't read this test file ({error})")
    for problem in problems:
        print(f"::error::{problem}")
    print(f"Checked {len(cs_files)} C# and {len(ts_files)} TypeScript test files: {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
