# Repository settings (one-time, about 2 minutes on a phone)

The repository is private on GitHub's free plan, so GitHub can't lock `main` (see [ADR 0005](adr/0005-private-repository-on-free-plan.md)). These settings are the free ones worth turning on. They work in Safari on iPhone; if a page looks cramped, tap **aA** in the address bar and choose **Request Desktop Website**.

## Dependabot

1. Open https://github.com/callumwilkinson/budget-app/settings/security_analysis
2. Turn on **Dependabot alerts** and **Dependabot security updates**.

## Tidy merges

1. Open https://github.com/callumwilkinson/budget-app/settings
2. Under **Pull Requests**, tick **Automatically delete head branches**.

## If the repository ever goes public or onto a paid plan

1. Open https://github.com/callumwilkinson/budget-app/settings/rules and tap **New ruleset**, then **New branch ruleset**.
2. Name it `protect main`, set **Enforcement status** to **Active**, and under **Target branches** add the default branch.
3. Tick **Restrict deletions**, **Require a pull request before merging** (0 approvals), **Require status checks to pass** with the `quality-gate` check, and **Block force pushes**. Leave the bypass list empty, then tap **Create**.
4. Ask Claude to restore the CodeQL job in CI.
