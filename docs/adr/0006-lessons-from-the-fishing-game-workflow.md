# 6. Lessons from the Fishing Game workflow

- Status: Accepted
- Date: 2026-12-23

## Context

The owner ran a second project, a browser fishing game, with a different AI assistant and a workflow that grew out of this one. Its handoff report listed what had gone wrong and which controls helped. Tests here showed that some gates could pass without checking anything, that an approval outlived later changes, and that a green Claude review could mean no review.

## Decision

Adopt what closes a gap found here:

- Checks that ran nothing fail, tests that can't fail are refused, and removing a test needs a written reason.
- The specification and the architecture tests are frozen, and an approval covers only the commits it was given for and must be Callum's own tap.
- The workflow files are checked for mistakes and unsafe settings.
- `scripts/merge_pr.sh` merges only the exact commit that passed, on top of all of main.
- The working rules in `CLAUDE.md` on planning, reviewing and merging.

Leave out:

- **The owner pressing the merge button.** He doesn't review changes line by line, so it would add waiting and no safety.
- **Three approval signals and a separate account for the agent.** One label that expires when the PR changes gives most of the protection.
- **A progress file in the repository.** Every update would cost a PR and a full check run.
- **A coverage target for the web app.** Mutation testing already counts untested code as a failure.
- **Freezing every test file.** New tests should need no permission; only removals need a reason.

## Consequences

Changing a gate takes longer, because each push after approval needs the label again. The merge rule still depends on agents using the script. Since the repository became public, GitHub also refuses a merge until the required checks pass, but that doesn't replace the script ([ADR 0010](0010-public-repository.md)).
