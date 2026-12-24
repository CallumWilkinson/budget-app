#!/usr/bin/env python3
"""Fails when a test breaks the project's test conventions (see CLAUDE.md).

C# tests ([Fact]/[Theory], whatever the method's modifiers, return type or layout):
  - named Given_Context_When_Action_Then_ExpectedBehaviour
  - contain one // Given, // When and // Then comment, in that order
  - make exactly one Awesome Assertions assertion (one .Should() call), and no xUnit Assert calls
  - are never skipped (Skip =), and use no other test attribute (a subclass, an alias or a third-party one)
TypeScript tests (it/test in web/src/**/*.test.ts(x) and every Playwright test file in web/e2e):
  - titled with a string literal reading "Given ..., When ..., Then ..."
  - contain the same three comments, in order
  - make exactly one expect() assertion
  - are never skipped, focused, inverted or parametrized (.skip, skip(), .fixme, .only, .todo, .fails,
    .fail, .skipIf, .runIf, .each, .for)
Both: the assertion always runs and can always fail. It is a plain statement after // Then, not nested in a
block, a lambda or a call, not assigned or discarded, not behind "?.", and awaited when it is asynchronous. Tests don't
return early or catch exceptions, assertions live only in tests (and C# Assertions folders), and the test and
assertion functions keep their own names. To wait for something, await findBy...() or expect.poll().
test_check_test_conventions.py holds examples of each case.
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
# Comments and literals (strings, characters, regular expressions). One pattern finds them all, so "//" in a
# string isn't read as a comment.
CS_NOT_CODE = re.compile(
    r"//[^\n]*|/\*.*?\*/|\"{3,}.*?\"{3,}|\$?@\$?\"(?:[^\"]|\"\")*\"|\"(?:\\.|[^\"\\\n])*\"|'(?:\\[^\n]+?|[^'\\\n])'", re.S
)
TS_NOT_CODE = re.compile(
    r"//[^\n]*|/\*.*?\*/|(?<=[(,=:\[!&|?{};])\s*/(?![/*])(?:\\.|\[(?:\\.|[^\]\\\n])*\]|[^/\\\n\[])+/|\"(?:\\.|[^\"\\\n])*\"|'(?:\\.|[^'\\\n])*'|`(?:\\.|[^`\\])*`", re.S
)
CS_ASSERTION = re.compile(r"\.\s*Should\s*\(")
CS_OTHER_ASSERTION = re.compile(r"\bXunit\.Assert\b|\bAssert\s*\.|=\s*Assert\s*;|\bAssertionScope\b")
TS_TEST_FILE = re.compile(r"\.(?:spec|test)\.[cm]?[jt]sx?$")
TS_CALL = re.compile(r"(?<![\w$.])(?:it|test|base)(?:\.(?:concurrent|sequential))*\s*\(")
TS_TITLE_LITERAL = re.compile(r"\s*(['\"`])((?:\\.|(?!\1)[^\\])*)\1", re.S)
# What must follow the title: ", async ({ page }) => {", with any options before the function.
TS_TEST_FUNCTION = re.compile(r"\s*,\s*(?:\{[^{}]*\}\s*,\s*)?(?:async\s*)?\([^()]*\)\s*=>\s*(?=\{)")
TS_SKIP = re.compile(
    r"\b(?:it|test|describe|suite)\.(?:skip|fixme|only|todo|fails?|skipIf|runIf|each|for)\b"
    r"|(?<![\w$.])skip\s*\(|\.\s*(?:skip|fixme|fail)\s*\("
)
TS_GROUP = re.compile(r"(?<![\w$.])(?:it|test|base|describe|suite|vi\.setConfig)(?:\.\w+)*\s*\(")
# test("...", { skip: true }, ...). Retries would hide a test that fails some of the time.
TS_SKIP_OPTION = re.compile(r"\b(?:skip|only|todo|fails|fixme|retry|retries|repeats)\s*:")
TS_ASSERTION = re.compile(r"\bexpect\s*(?:\.\s*(?:soft|poll)\s*)?\(")
# Checks that pass for a promise nobody awaited, or for any wrong value.
TS_WEAK_CHECK = re.compile(r"\.\s*(?:toBeTruthy|toBeDefined|not\s*\.\s*(?:toBeNull|toBeUndefined|toBeFalsy|toBe\s*\(\s*(?:null|undefined|false)))\b")
TS_OTHER_ASSERTION = re.compile(r"(?<![\w$.])assert\s*[.(]")
TS_SOFT = re.compile(r"\bexpect\s*\.\s*soft\b")
# import { it as spec }, const check = expect, { check: expect }. Playwright fixtures need "test as base".
TS_RENAMED = re.compile(r"\b(?:expect|it|test)\s+as\s+(?!base\b)\w+|[=:]\s*(?:expect|it|test)\b(?!\s*[(.])")
# "x = ..." or "x => ..." is fine; this finds "=" on its own, not ==, <=, =>.
ASSIGNMENT = re.compile(r"(?<![=!<>])=(?![=>])")
CS_ATTRIBUTES = re.compile(r"(?:\A|(?<=[\]{};]))\s*(?=\[)")
CS_SKIP = re.compile(r"\bSkip\s*=(?!=)")  # on [Fact], [Theory] or [InlineData]
TS_TITLE = re.compile(r"^Given .+, When .+, Then .+$")


def body_after(text: str, index: int, brackets: str = "{}") -> str:
    """Returns the block between the first opening bracket at or after index and its partner, with both."""
    start = text.index(brackets[0], index)
    depth = 0
    for position in range(start, len(text)):
        depth += {brackets[0]: 1, brackets[1]: -1}.get(text[position], 0)
        if depth == 0:
            return text[start : position + 1]
    raise ValueError("Unbalanced brackets")


def only_code(text: str, not_code: re.Pattern[str]) -> str:
    """Blanks out comments and strings but keeps every offset, so their contents aren't read as code."""
    return not_code.sub(lambda match: re.sub(r"[^\n]", " ", match.group(0)), text)


def section_problems(body_text: str) -> list[str]:
    """Checks for one // Given, // When and // Then comment, in that order."""
    sections = re.findall(r"^\s*// (Given|When|Then)\b", body_text, re.M)
    if sections == ["Given", "When", "Then"]:
        return []
    return [f"needs one // Given, // When and // Then comment, in that order (found: {', '.join(sections) or 'none'})"]


def without_arguments(code: str) -> str:
    """Drops everything in round brackets, leaving the calls themselves: a.B(c => c?.D) becomes a.B."""
    while (shorter := re.sub(r"\([^()]*\)", "", code)) != code:
        code = shorter
    return code


def returns_early(body: str) -> bool:
    """Reports a return that belongs to the test itself, not to a lambda or local function inside it."""
    in_function = [False]
    for match in re.finditer(r"[{}]|\breturn\b", body[1:-1]):
        if match.group(0) == "}":
            in_function.pop()
        elif match.group(0) == "return":
            if not in_function[-1]:
                return True
        else:
            header = re.split(r"[;{}]", body[1 : match.start() + 1])[-1].strip()
            control = re.match(r"(?:if|else|for|foreach|while|do|switch|using|lock|try|catch|finally)\b", header)
            in_function.append(in_function[-1] or not control or header.endswith("=>"))
    return False


def find_assertions(code: str, assertion: re.Pattern[str]) -> list[re.Match[str]]:
    """Finds assertions, leaving out NetArchTest rules such as types.Should().BeSealed().GetResult()."""
    return [m for m in assertion.finditer(code) if not re.search(r"\.\s*GetResult\b", without_arguments(code[m.start() : code.find(";", m.start())]))]


def assertion_problems(body_text: str, body: str, assertion: re.Pattern[str], name: str) -> list[str]:
    """Checks that a test makes one assertion, which always runs and can always fail.

    body is body_text with comments and literals blanked out.
    """
    problems = []
    if returns_early(body):
        problems.append("must not return early, because the assertion might never run")
    if re.search(r"(?<!\.)\b(?:try|catch)\b", body):
        problems.append("must not use try or catch, which can hide a failed assertion")
    found = find_assertions(body, assertion)
    if len(found) != 1:
        return [*problems, f"has {len(found)} {name} assertions, expected exactly 1"]
    start = found[0].start()
    then = re.search(r"^\s*// Then\b", body_text, re.M)
    if then and start < then.start():
        problems.append("the assertion must come after // Then")
    before = body[:start]
    if before.count("{") - before.count("}") != 1 or before.count("(") != before.count(")"):
        problems.append("the assertion must not be nested in a block, lambda or call, where it might never run")
    # lead is what comes before the assertion in its statement; checks is the chain of calls after it.
    lead = without_arguments(before[max(before.rfind(character) for character in ";{}") + 1 :])
    subject_end = body.index("(", start) + len(body_after(body, start, "()"))
    checks = without_arguments(body[subject_end : body.find(";", subject_end)])
    if not re.match(r"\s*\.\s*\w", checks):
        problems.append("the assertion checks nothing; call a check on it, such as Be() or toBe()")
    if re.search(r"\.\s*(?:catch|then)\b", checks):
        problems.append("the assertion's failure must not be caught")
    # In TypeScript only "await" may come before expect(). In C# the value under test comes before .Should().
    if lead.strip() not in ("", "await") if assertion is TS_ASSERTION else ASSIGNMENT.search(lead) or "=>" in lead:
        problems.append("the assertion must be a plain statement, not assigned, discarded or conditional")
    if re.search(r"\?\s*[.\[]", lead):
        problems.append("the assertion must not be skipped when a value is null (?. or ?[)")
    if re.search(r"\.\s*(?:\w+Async|resolves|rejects)\b", checks) and not re.match(r"\s*await\b", lead):
        problems.append("an asynchronous assertion must be awaited")
    # LoadAsync(id).Should().NotBeNull() looks at the task, which is never null. So does budget.Should() after
    # var budget = LoadAsync(id);
    subject = re.match(r"\s*(\w+)", lead)
    holds_task = subject and re.search(rf"\b{subject[1]}\s*=(?!>|[^;]*(?:=>|\bawait\b))[^;]*\w+Async\b", without_arguments(before))
    if (re.search(r"\w+Async(?:<.*>)?\s*$", lead) and not re.match(r"\s*await\b", lead)) or holds_task:
        problems.append("the value must be awaited before it is checked")
    return problems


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


def read_test_method(code: str, attribute: re.Match[str]) -> tuple[str, int]:
    """Returns the name of the test method that a [Fact] or [Theory] marks, and where its body starts."""
    signature_start = after_attributes(code, attribute.end())
    body = re.compile(r"\{|=>").search(code, signature_start)
    if not body:
        raise ValueError("No method body")
    return method_name(code[signature_start : body.start()]), body.start()


def check_csharp(text: str, file: str) -> list[str]:
    code = only_code(text, CS_NOT_CODE)
    attributes = [body_after(code, match.end(), "[]") for match in CS_ATTRIBUTES.finditer(code)]
    problems = [f"{file}: skipped test (Skip =) is not allowed" for attribute in attributes if CS_SKIP.search(attribute)]
    problems += [
        f"{file}: '{m.group(0).strip()}' is not allowed; mark tests with [Fact] or [Theory]"
        for m in CS_OTHER_TEST_ATTRIBUTE.finditer(code)
    ]
    problems += [
        f"{file}: '{m.group(0).strip()}' is not allowed; use one Awesome Assertions .Should() instead"
        for m in CS_OTHER_ASSERTION.finditer(code)
    ]
    problems += [f"{file}: '#if' is not allowed in tests; it can compile code out" for _ in re.finditer(r"^\s*#\s*if\b", code, re.M)]
    if CS_TEST.search(code) and re.search(r"\babstract\s+(?:\w+\s+)*class\b", code):
        problems.append(f"{file}: xUnit never runs the tests in an abstract class; keep base classes in their own file")
    assertions_in_tests = 0
    for match in CS_TEST.finditer(code):
        try:
            name, body_start = read_test_method(code, match)
        except (AttributeError, ValueError):
            line = code.count("\n", 0, match.start()) + 1
            problems.append(f"{file}:{line}: can't read the test method after this attribute")
            continue
        where = f"{file}: {name}"
        if code.startswith("=>", body_start):
            problems.append(f"{where}: test must have a block body with Given/When/Then comments")
            continue
        body = body_after(code, body_start)
        body_text = text[body_start : body_start + len(body)]
        assertions_in_tests += len(find_assertions(body, CS_ASSERTION))
        if not CS_NAME.match(name):
            problems.append(f"{where}: name must be Given_Context_When_Action_Then_ExpectedBehaviour")
        problems += [f"{where}: {p}" for p in section_problems(body_text) + assertion_problems(body_text, body, CS_ASSERTION, ".Should()")]
    if "/Assertions/" not in file and len(find_assertions(code, CS_ASSERTION)) > assertions_in_tests:
        problems.append(f"{file}: .Should() is used outside a test; only tests and Assertions folders may assert")
    return problems


def check_typescript(text: str, file: str) -> list[str]:
    code = only_code(text, TS_NOT_CODE)
    if not TS_TEST_FILE.search(file):
        return [f"{file}: '{m.group(0)}' is used outside a test file; only tests may assert" for m in re.finditer(r"\bexpect\s*[.(]|[=:]\s*expect\b|\bexpect\s+as\b|(?<![\w$.])assert\s*[.(]", code)]
    problems = [f"{file}: '{m.group(0)}' is not allowed" for m in TS_SKIP.finditer(code)]
    if file.startswith("web/src/") and not re.search(r"\.test\.tsx?$", file):
        problems.append(f"{file}: Vitest never runs this file; name it *.test.ts or *.test.tsx")
    problems += [f"{file}: '{m.group(0)}' passes for almost any value; check the exact value" for m in TS_WEAK_CHECK.finditer(code)]
    for group in TS_GROUP.finditer(code):
        options = re.split(r"=>|\bfunction\b", body_after(code, group.start(), "()"))[0]
        problems += [f"{file}: '{option.group(0)}' is not allowed" for option in TS_SKIP_OPTION.finditer(options)]
    problems += [f"{file}: '{m.group(0)}' is not allowed; use one expect() instead" for m in TS_OTHER_ASSERTION.finditer(code)]
    problems += [f"{file}: 'expect.soft' is not allowed; the test would carry on after a failure" for _ in TS_SOFT.finditer(code)]
    problems += [f"{file}: '{m.group(0).strip()}' renames a test function, which would hide it from this check" for m in TS_RENAMED.finditer(code)]
    assertions_in_tests = 0
    for call in TS_CALL.finditer(code):
        line = code.count("\n", 0, call.start()) + 1
        match = TS_TITLE_LITERAL.match(text, call.end())
        function = match and TS_TEST_FUNCTION.match(code, match.end())
        if not function:
            problems.append(f"{file}:{line}: a test needs a string literal title, then () => {{ ... }}")
            continue
        title = match.group(2)
        where = f"{file}: '{title}'"
        body = body_after(code, function.end())
        body_text = text[function.end() : function.end() + len(body)]
        assertions_in_tests += len(TS_ASSERTION.findall(body))
        if not TS_TITLE.match(title):
            problems.append(f"{where}: title must read 'Given ..., When ..., Then ...'")
        problems += [f"{where}: {p}" for p in section_problems(body_text) + assertion_problems(body_text, body, TS_ASSERTION, "expect()")]
    if len(TS_ASSERTION.findall(code)) > assertions_in_tests:
        problems.append(f"{file}: expect() is used outside a test; only tests may assert")
    return problems


def main() -> int:
    cs_files = sorted(
        f for f in (ROOT / "tests").rglob("*.cs") if not {"bin", "obj"} & set(f.relative_to(ROOT).parts)
    )
    # Every web file, not only tests, so an expect() hidden in a helper is found too.
    ts_files = sorted(f for folder in ("src", "e2e") for f in (ROOT / "web" / folder).rglob("*") if re.search(r"\.[cm]?[jt]sx?$", f.name))
    problems = []
    for file in cs_files + ts_files:
        name = file.relative_to(ROOT).as_posix()
        check = check_csharp if file.suffix == ".cs" else check_typescript
        try:
            problems += check(file.read_text(encoding="utf-8"), name)
        except ValueError as error:  # unbalanced braces or brackets
            problems.append(f"{name}: can't read this test file ({error})")
    for problem in problems:
        print(f"::error::{problem}")
    print(f"Checked {len(cs_files)} C# and {len(ts_files)} web files: {len(problems)} problem(s).")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
