"""Examples for check_removed_tests.py. Run by scripts/check.sh conventions."""
import unittest
from collections import Counter

from check_removed_tests import test_names, unexplained

NAME = "Given_A_When_B_Then_C"
TITLE = "Given a, When b, Then c"


class RemovedTests(unittest.TestCase):
    def test_finds_csharp_tests_but_not_methods_without_an_attribute(self) -> None:
        source = f"class T {{ [Fact] public void {NAME}() {{ }} public void Given_X_When_Y_Then_Z() {{ }} }}"
        self.assertEqual(test_names("tests/A.cs", source), [NAME])

    def test_finds_web_tests_but_not_commented_out_ones(self) -> None:
        source = f"test('{TITLE}', () => {{}});\n// test('Given x, When y, Then z', () => {{}});"
        self.assertEqual(test_names("web/e2e/a.spec.ts", source), [TITLE])

    def test_a_reason_must_name_the_test(self) -> None:
        for description, expected in {
            f"Removed test: {NAME} - replaced by the event version": [],
            f"- Removed test: `{NAME}` - replaced by the event version": [],
            f"Removed test: {NAME}": [NAME],
            f"Removed test: {NAME}IsRounded - replaced by the event version": [NAME],
            f"<!-- Removed test: {NAME} - replaced by the event version -->": [NAME],
            f"Removed test: {NAME} - old": [NAME],
            "Removed test: another - replaced by the event version": [NAME],
            "": [NAME],
        }.items():
            with self.subTest(description):
                self.assertEqual(unexplained(Counter([NAME]), description), expected)


if __name__ == "__main__":
    unittest.main()
