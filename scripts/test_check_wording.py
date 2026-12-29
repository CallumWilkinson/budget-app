"""Examples for check_wording.sh. Run by scripts/check.sh conventions."""
import shutil
import subprocess
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).with_name("check_wording.sh")
WORD = "stu" + "dent"  # in two parts, so that the check passes on this file


class Wording(unittest.TestCase):
    def test_finds_the_wrong_words_but_allows_a_loan(self) -> None:
        for description, content, expected in [
            ("the right words", "a self-taught developer", 0),
            ("the word", f"a {WORD}", 1),
            ("capitals and more than one", f"{WORD.upper()}S", 1),
            ("a line break", f"an engineering\n{WORD}", 1),
            ("the other word", "Under" + "graduate", 1),
            ("a binary file", f"\0{WORD}", 1),
            ("a loan", f"{WORD.title()} loan, {WORD}'s loan, {WORD}s' loans, {WORD}Loan", 0),
        ]:
            with self.subTest(description), tempfile.TemporaryDirectory() as folder:
                scripts = Path(folder, "scripts")
                scripts.mkdir()
                shutil.copy(SCRIPT, scripts)
                Path(folder, "page.md").write_text(content)
                subprocess.run(["git", "init", "--quiet", folder], check=True)
                subprocess.run(["git", "-C", folder, "add", "."], check=True)
                result = subprocess.run([scripts / SCRIPT.name], capture_output=True)
                self.assertEqual(result.returncode, expected)


if __name__ == "__main__":
    unittest.main()
