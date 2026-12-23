"""Examples for check_approval.py. Run by scripts/check.sh conventions."""
import unittest

from check_approval import is_approved

PUSHED_AT = "2026-12-23T08:00:00Z"
BEFORE = "2026-12-23T07:59:59Z"
AFTER = "2026-12-23T08:00:01Z"
LATER = "2026-12-23T08:00:02Z"


def label(event: str, created_at: str, name: str = "gates-approved", actor: str = "Owner", app: dict | None = None) -> dict:
    return {"event": event, "created_at": created_at, "label": {"name": name}, "actor": {"login": actor}, "performed_via_github_app": app}


class Approval(unittest.TestCase):
    def test_only_the_owners_own_label_added_after_the_latest_push_counts(self) -> None:
        for description, events, expected in [
            ("never labelled", [], False),
            ("labelled after the push", [label("labeled", AFTER)], True),
            ("labelled before the push", [label("labeled", BEFORE)], False),
            ("labelled in the same second", [label("labeled", PUSHED_AT)], False),
            ("label removed", [label("labeled", AFTER), label("unlabeled", LATER)], False),
            ("labelled again", [label("labeled", BEFORE), label("unlabeled", AFTER), label("labeled", LATER)], True),
            ("another label", [label("labeled", AFTER, "documentation")], False),
            ("another label added later", [label("labeled", AFTER), label("labeled", LATER, "documentation")], True),
            ("labelled by Claude", [label("labeled", AFTER, app={"slug": "claude"})], False),
            ("labelled by a workflow", [label("labeled", AFTER, actor="github-actions[bot]")], False),
            ("labelled by Claude, then by the owner", [label("labeled", BEFORE, app={"slug": "claude"}), label("unlabeled", AFTER), label("labeled", LATER)], True),
            ("labelled by the owner, then again by Claude", [label("labeled", AFTER), label("unlabeled", LATER, app={"slug": "claude"}), label("labeled", LATER, app={"slug": "claude"})], False),
            ("other events", [label("labeled", AFTER), {"event": "assigned", "created_at": LATER}], True),
        ]:
            with self.subTest(description):
                self.assertEqual(is_approved(events, PUSHED_AT, "Owner"), expected)


if __name__ == "__main__":
    unittest.main()
