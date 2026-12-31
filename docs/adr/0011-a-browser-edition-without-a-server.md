# 11. A browser edition without a server

- Status: Accepted
- Date: 2026-12-24
- Supersedes: [ADR 0009](0009-one-image-on-fly.md), for putting the app online

## Context

Callum wants to show the app to anybody, and let them use it with their own bank files, without ever holding their money data. A hosted server would hold it, whatever a privacy policy promises.

## Decision

**The same C# runs inside the browser.** `BudgetLedger.Local` answers the same addresses as the API, using the same Application and Domain code. `BudgetLedger.Browser` compiles it to WebAssembly with .NET's own SDK. The React app asks it instead of a server, so there is one set of screens and one set of money rules. The Windows app shows these same pages (ADR 0012).

**The budget stays in the browser's own database.** It is saved as events, one line of text each, exactly as they happened. A backup is those lines in a file, after a first line that says how many there are. On a first visit the app starts with example money, so the same page is also the demo.

**It is a folder of plain files on GitHub Pages.** After a first visit a service worker keeps a copy, so the app opens without the internet. CI publishes the exact files that its end-to-end tests used, and only from `main`, after every gate passed.

**The claim is tested.** One test reads a bank file, saves spending, makes a backup and expects that no request leaves the browser. The page's security policy also forbids it to send requests to any other site, and an architecture test keeps networking out of `BudgetLedger.Local`, Application and Domain.

**The two editions can't drift apart.** Both answer from one list of addresses in Application (`AppAddresses`), so a new request is added in one place. Until January 2027 each had its own copy. One test sends the same requests to the API and to `BudgetLedger.Local`, compares every answer, and fails when the API has an address that the test doesn't use.

Things we tried or considered instead:

- Rewriting the money rules in TypeScript: two versions of the same rules, and none of the existing tests.
- Blazor: a second set of screens, or a rewrite of the first.
- A hosted demo with sign-in on Fly.io: it costs money and holds other people's data.

## Consequences

- We say "your transactions never leave your computer", or "your data never leaves your device" on the first page and in the README (Callum's wording, 2026-12-29), not "nothing is ever sent": GitHub sees that somebody opened the page, as every web host does.
- Clearing the browser's data deletes the budget, and nobody else has a copy. The Backup page says so.
- Everybody who can use the computer's account can read the budget. It isn't encrypted.
- Sharing a budget and signing in need the server edition, which still runs with Docker.
- Everything that one GitHub account publishes on GitHub Pages shares one storage area in a visitor's browser. Callum's other sites there could read the budget, so nothing untrusted may be published on that account.
- The events' names and fields can never change, because people hold the only copies. `SavedFormatTests` keeps a line of every kind from the first version.
- The first visit downloads about 5 MB.
