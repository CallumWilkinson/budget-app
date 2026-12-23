#!/usr/bin/env python3
"""Fails when a pull request removes a test without saying why.

A test that exists where the branch left main but not on the branch counts as removed, and so does a renamed
one. Each needs a line in the pull request's description, so a test can't disappear unnoticed:

    Removed test: <its full name or title> - <why it is no longer needed, in at least 10 characters>

frozen-gates.yml runs this from main's copy. It only reads the PR's files through git and never runs them.
Usage: PR_BODY="<description>" scripts/check_removed_tests.py <base-ref> <head-ref>
"""
import os
import re
import subprocess
import sys
from collections import Counter

from check_test_conventions import CS_NOT_CODE, CS_TEST, TS_CALL, TS_NOT_CODE, TS_TEST_FILE, TS_TITLE_LITERAL, only_code, read_test_method

SHORTEST_REASON = 10


def git(*arguments: str) -> str:
    return subprocess.run(["git", *arguments], capture_output=True, text=True, check=True).stdout


def test_names(file: str, text: str) -> list[str]:
    if file.endswith(".cs"):
        code = only_code(text, CS_NOT_CODE)
        return [read_test_method(code, match)[0] for match in CS_TEST.finditer(code)]
    titles = (TS_TITLE_LITERAL.match(text, call.end()) for call in TS_CALL.finditer(only_code(text, TS_NOT_CODE)))
    return [title.group(2) for title in titles if title]


def tests_at(commit: str) -> Counter[str]:
    files = [name for name in git("ls-tree", "-r", "-z", "--name-only", commit).split("\0") if name.startswith(("tests/", "web/"))]
    files = [file for file in files if file.endswith(".cs") or TS_TEST_FILE.search(file)]
    return Counter(name for file in files for name in test_names(file, git("show", f"{commit}:{file}")))


def unexplained(removed: Counter[str], description: str) -> list[str]:
    visible = re.sub(r"<!--.*?-->", "", description, flags=re.S)
    explanations = re.findall(r"^\W*Removed test:[ `]*(.*)$", visible, re.M)
    return [
        name
        for name in removed.elements()
        if not any(re.match(rf"{re.escape(name)}[ `]*[-:] *\S.{{{SHORTEST_REASON - 1}}}", line) for line in explanations)
    ]


def main() -> int:
    base, head = sys.argv[1:]
    removed = tests_at(git("merge-base", base, head).strip()) - tests_at(head)
    problems = unexplained(removed, os.environ["PR_BODY"].replace("\r", ""))
    for name in problems:
        print(f"::error::Removed without a reason: {name}. Add 'Removed test: {name} - <reason, at least {SHORTEST_REASON} characters>' to the PR description.")
    print(f"{removed.total()} test(s) removed, {len(problems)} without a reason.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
