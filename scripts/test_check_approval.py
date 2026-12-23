"""Examples for check_approval.py. Run by scripts/check.sh conventions."""
import unittest

from check_approval import is_approved

PUSHED_AT = "2026-12-23T08:00:00Z"
BEFORE = "2026-12-23T07:59:59Z"
AFTER = "2026-12-23T08:00:01Z"
LATER = "2026-12-23T08:00:02Z"


def label(event: str, created_at: str, name: str = "gates-approved") -> dict:
    return {"event": event, "created_at": created_at, "label": {"name": name}}


class Approval(unittest.TestCase):
    def test_only_a_label_added_after_the_latest_push_counts(self) -> None:
        for description, events, expected in [
            ("never labelled", [], False),
            ("labelled after the push", [label("labeled", AFTER)], True),
            ("labelled before the push", [label("labeled", BEFORE)], False),
            ("labelled in the same second", [label("labeled", PUSHED_AT)], False),
            ("label removed", [label("labeled", AFTER), label("unlabeled", LATER)], False),
            ("labelled again", [label("labeled", BEFORE), label("unlabeled", AFTER), label("labeled", LATER)], True),
            ("another label", [label("labeled", AFTER, "documentation")], False),
            ("another label added later", [label("labeled", AFTER), label("labeled", LATER, "documentation")], True),
            ("other events", [label("labeled", AFTER), {"event": "assigned", "created_at": LATER}], True),
        ]:
            with self.subTest(description):
                self.assertEqual(is_approved(events, PUSHED_AT), expected)


if __name__ == "__main__":
    unittest.main()
