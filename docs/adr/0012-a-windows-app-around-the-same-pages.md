# 12. A Windows app around the same pages

- Status: Accepted
- Date: 2026-12-31

## Context

Callum wants three ways to use the app: in a browser, on a developer's own computer by following the README, and as an app from the Microsoft Store that needs no setup and no Docker. In a browser, clearing the browser's data deletes the budget.

## Decision

**The Windows app is a window around the browser edition.** `BudgetLedger.Windows` shows the same built files with WebView2, the part of Microsoft Edge that comes with Windows 11 and nearly every Windows 10. On a computer without it, the app says so and opens Microsoft's page for it. The screens, the C# in WebAssembly and the money rules are the same files, so there is nothing extra to keep in step.

**Only the place where the budget is saved differs.** The pages keep their lines in one file, `budget.txt` in the person's own app data folder, instead of the browser's database. `BudgetFile` writes a new file and then swaps it with the old one, so a power cut can't leave half a budget. A backup works in both editions.

**The window only shows the app.** A link to a website opens in the person's own browser. The page's security policy refuses requests to other sites, as it does in a browser. We switched off WebView2's address check and crash reports, which would tell Microsoft about the pages.

**Its tests run on Windows.** Playwright starts the real program on a Windows machine in CI and uses it as a person would. An architecture test keeps networking and the money rules out of the program itself.

Things we considered instead:

- `BudgetLedger.Local` running directly in the Windows program, as ADR 0011 expected: a second way to connect the pages to the C#, for the same answers.
- Electron: it brings a whole browser and a second language for the program.
- Only installing the web page as an app from Edge: the budget would still go when the browser's data is cleared.

## Consequences

- WebView2 [sends Microsoft some technical data](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/data-privacy) that an app can't switch off. The privacy page says so. We say "your transactions never leave your computer", not "nothing is ever sent".
- .NET comes with the app, so nobody has to install it, but the app is about 150 MB.
- Only one window can be open at a time, because two would overwrite each other's budget.
- Removing the app deletes the budget. The Backup page says so.
- The file isn't encrypted. Everybody who can use the computer's account can read it.
