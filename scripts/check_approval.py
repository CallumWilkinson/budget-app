#!/usr/bin/env python3
"""Prints true when Callum added the gates-approved label after the latest push to the pull request, else false.

The label stays on a pull request when new commits are pushed, so its presence doesn't show that what would
be merged was approved. Claude acts under Callum's GitHub account, but GitHub records that it did so through an
app; a label that Callum adds on github.com has no app. frozen-gates.yml runs this from main's copy.
Usage: GH_TOKEN=... GITHUB_REPOSITORY=<owner/name> scripts/check_approval.py <pull-request-number> <head-sha> <head-branch>
"""
import json
import os
import subprocess
import sys
from urllib.parse import quote


def is_approved(events: list[dict], pushed_at: str, owner: str) -> bool:
    changes = [event for event in events if event.get("label", {}).get("name") == "gates-approved"]
    if not changes:
        return False
    latest = changes[-1]
    by_owner = latest["actor"]["login"] == owner and latest["performed_via_github_app"] is None
    return latest["event"] == "labeled" and latest["created_at"] > pushed_at and by_owner


def github(path: str) -> list[dict]:
    command = ["gh", "api", "--paginate", f"repos/{os.environ['GITHUB_REPOSITORY']}/{path}", "--jq", ".[]"]
    return [json.loads(line) for line in subprocess.run(command, stdout=subprocess.PIPE, text=True, check=True).stdout.splitlines()]


def main() -> None:
    number, head, branch = sys.argv[1:]
    latest_push = github(f"activity?per_page=100&ref={quote(f'refs/heads/{branch}', safe='')}")[0]
    if latest_push["after"] != head:
        sys.exit(f"::error::{head} is no longer the latest commit on {branch}.")
    owner = os.environ["GITHUB_REPOSITORY"].split("/")[0]
    print(str(is_approved(github(f"issues/{number}/events?per_page=100"), latest_push["timestamp"], owner)).lower())


if __name__ == "__main__":
    main()
