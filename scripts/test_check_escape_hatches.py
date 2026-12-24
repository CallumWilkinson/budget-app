"""Examples for check_escape_hatches.py. Run by scripts/check.sh conventions."""
import unittest

from check_escape_hatches import problems_in


class EscapeHatches(unittest.TestCase):
    def test_finds_an_opt_out_however_it_is_written(self) -> None:
        for description, name, content, expected in [
            ("ordinary code", "src/A.cs", b"public class A;", 0),
            ("an accent", "src/A.cs", "// café".encode(), 0),
            ("an accent written as a code", "tests/A.cs", rb'"Caf\u00e9"', 0),
            ("an attribute", "src/A.cs", b"[SuppressMessage]", 1),
            ("an attribute with a letter written as a code", "src/A.cs", rb"[Suppress\u004dessage]", 1),
            ("an attribute with a letter written as a long code", "src/A.cs", rb"[Suppress\U0000004dessage]", 1),
            ("an attribute with an invisible character, which C# ignores", "src/A.cs", "[Suppress\u200dMessage]".encode(), 1),
            ("an attribute with an invisible character written as a code", "src/A.cs", rb"[Suppress\u200dMessage]", 1),
            ("an unusual space, which C# allows", "src/A.cs", b"#pragma warning\fdisable", 1),
            ("a control character, which C# reads as a space", "src/A.cs", b"#pragma warning\x1adisable", 1),
            ("no space, which Stryker allows", "src/A.cs", b"// Strykerdisable all", 1),
            ("a web comment", "web/src/a.ts", b"// @ts-ignore", 1),
            ("a web comment with an invisible character, which Knip doesn't skip", "web/src/a.ts", "/** @public\u200dx */".encode(), 1),
            ("a C# opt-out in a document", "docs/a.md", b"SuppressMessage", 0),
        ]:
            with self.subTest(description):
                self.assertEqual(len(problems_in(name, content)), expected)

    def test_refuses_a_file_that_a_check_cannot_read(self) -> None:
        for description, name, content, expected in [
            ("an invalid character", "src/A.cs", b"#pragma warning disable\n// caf\xe9", 1),
            ("another encoding", "src/A.cs", "#pragma warning disable".encode("utf-16"), 1),
            ("a zero byte, which makes git call the file binary", "docs/a.md", b"text\0", 1),
            ("a file name in capitals", "src/A.CS", b"public class A;", 1),
            ("an image", "docs/a.png", b"\x89PNG\0", 0),
        ]:
            with self.subTest(description):
                self.assertEqual(len(problems_in(name, content)), expected)


if __name__ == "__main__":
    unittest.main()
