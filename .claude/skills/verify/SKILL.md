---
name: verify
description: "Use the running app at phone size to check a change, and try to break it. Use before opening a pull request that changes what the app does or shows, but not for docs, tests, refactors or CI alone."
---

Passing tests are not enough here: use the change the way a person on a phone would.

## 1. Start the app

Start what the change touches. When both editions show it, use both. Run `npm ci` in `web` first, and the servers in the background.

- **Browser edition** (about 30 seconds to build): `scripts/build_browser.sh`, then `cd web && npx vite preview --outDir ../artifacts/browser`, on http://localhost:4173. It opens with example money.
- **Server edition**: `docker compose up db -d --wait`, `dotnet run --project src/BudgetLedger.Api` and `cd web && npm run dev`, on http://localhost:5173. Sign up with any email, then choose "Try it with example money".

In a cloud container, `sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0` installs .NET, and `sudo dockerd` starts Docker. This doesn't need the app's Docker images.

## 2. Use the change

Write a throwaway Playwright script outside the repository (`devices['Pixel 7']`, and print page errors). In a cloud container `require('playwright')` finds the installed browser. Elsewhere, run the script with `NODE_PATH=<repository>/web/node_modules` and require `@playwright/test`. Do the whole task by tapping and typing. Call the API only to set up what the change doesn't touch.

Then look at the screenshots yourself. Check that the numbers agree with the other pages that show them.

## 3. Try to break it

Pick at least five that fit the change:

- $0, one cent, a negative amount, a very large one, a very long name
- the same button tapped twice, Back halfway, a reload halfway
- a second account that was closed, corrected to match the bank, or opened later than the entry's date
- an archived envelope, an overspent one, no envelopes at all
- the first and last day of a month, a month with nothing in it
- a bank file with an empty line, the same file twice, a file from another account
- the same budget open in two tabs, or no internet (browser edition)
- dark mode, and text at 200%

A bug you find gets a failing test before its fix. One that was there before goes in its own pull request.

## 4. Say what happened

In the pull request, under "Tried in the app", list what you did, what you tried to break and what you saw. If the app didn't start, give the error and don't call the change verified. Delete the script and stop the servers.
