# Repository settings and approvals

The repository is public (see [ADR 0010](adr/0010-public-repository.md)). These settings live on GitHub, not in the code, so this page records them. They work in Safari on iPhone; if a page looks cramped, tap **aA** in the address bar and choose **Request Desktop Website**.

## Dependabot

1. Open https://github.com/callumwilkinson/budget-app/settings/security_analysis
2. Turn on **Dependabot alerts** and **Dependabot security updates**.

## Approve a change to the quality gates

Claude asks you for this only when a PR changes the rules or checks themselves.

1. Open the PR's link in Safari, signed in to GitHub.
2. Under **Labels**, tap the gear and choose **gates-approved**. If it's already ticked, untick it and close the list, then open the list again and tick it.

Your tap covers the PR as it is now. If Claude changes the PR afterwards, it will ask again.

## Put the browser edition online

1. Open https://github.com/callumwilkinson/budget-app/settings/pages
2. Under **Build and deployment**, set **Source** to **GitHub Actions**.

CI then publishes the app to https://callumwilkinson.github.io/budget-app/ after every merge.

## CodeQL

CodeQL runs from `ci.yml`. If GitHub offers its **default setup** under Settings, leave it off, because the two can't run together.

## Tidy merges

1. Open https://github.com/callumwilkinson/budget-app/settings
2. Under **Pull Requests**, tick **Automatically delete head branches**.

## Allow the frozen-gates check

GitHub blocks checks that start with `pull_request_target` on public repositories unless a policy allows them. Ours is safe, because it never runs a PR's code. Without this policy nothing can merge.

1. Open https://github.com/callumwilkinson/budget-app/settings, tap **Actions**, then **Policies**, and make a new policy.
2. Name it `Frozen gates` and set it to **Active**.
3. Target only the workflow `.github/workflows/frozen-gates.yml`. Targeting more would block the other checks.
4. Under **Restrict events**, allow `pull_request_target`, then save.

## Keep strangers' pull requests out

1. Open https://github.com/callumwilkinson/budget-app/settings
2. Under **Features**, set **Pull requests** to **Collaborators only**.

## Lock main

1. Open https://github.com/callumwilkinson/budget-app/settings/rules and tap **New ruleset**, then **New branch ruleset**.
2. Name it `protect main`, set **Enforcement status** to **Active**, and under **Target branches** add the default branch.
3. Tick **Restrict deletions**, **Require a pull request before merging** (0 approvals), **Require status checks to pass** with the `quality-gate`, `frozen-gates` and `commit-messages` checks and **Require branches to be up to date before merging**, and **Block force pushes**. Leave the bypass list empty, then tap **Create**.

## Turn on the Claude review (uses your Claude subscription, no API costs)

Every PR gets an AI code review as comments once this secret exists. It counts against your Claude plan's usage limits, the same as chatting. You need a computer with Claude Code installed for step 1, because the token is made in a terminal.

1. On a computer, open a terminal and run `claude setup-token`. Sign in when asked, then copy the long token it prints. Treat it like a password.
2. Open https://github.com/callumwilkinson/budget-app/settings/secrets/actions on your phone or computer.
3. Tap **New repository secret**. Name: `CLAUDE_CODE_OAUTH_TOKEN`. Secret: paste the token. Tap **Add secret**.
4. Make sure the Claude GitHub App can see this repository: https://github.com/apps/claude → **Configure**.

Until the secret exists, the review simply skips itself.
