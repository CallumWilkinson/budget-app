# 8. Saving ledgers and signing in

- Status: Accepted
- Date: 2026-12-23

## Context

Milestone 2 saves ledgers in PostgreSQL and puts them behind sign-in. The spec asks for Marten, projections and ASP.NET Core Identity.

## Decision

**One stream per household.** The stream's ID is the household's. PostgreSQL makes changes to one household wait for each other: each one loads the latest stream, applies one command and saves. So two people can't both assign the last $50.

**Balances come from replaying the stream; the list of entries is a projection.** Balances depend on the whole history, so they are worked out by the same `Ledger` that enforces the rules and can't disagree with it. The list of entries is a Marten projection, updated in the same transaction as the events.

**Every new user gets their own household.** The household's ID is stored in the encrypted sign-in cookie, never sent by the browser as an input, so a request can't name somebody else's.

**A second person joins with an invite link.** The link holds the household's ID and how many people it had, sealed with the same keys as the sign-in cookie, so nothing is stored and nobody can write their own. It works for a week and stops as soon as somebody joins. It can only be used to create a new account, because moving an existing one would leave its own budget behind.

**Identity keeps its users in Marten.** Identity still hashes passwords, counts failed tries and locks an account for 5 minutes after 5 of them. Guesses for one email are checked one at a time, so sending many at once doesn't get past that. Its usual Entity Framework store would add a second way of saving data, and migrations full of generated code that our checks refuse. The small `MartenUserStore` replaces it.

**Changing the password signs out every other device at once.** Each request checks that the cookie still belongs to the current password, which costs one small database read.

**Marten 9, not 10.** Marten 10 needs a new major version of Npgsql, and major versions need Callum's approval.

**API rules.** Money is sent as whole cents. A broken budget rule answers 422 with the reason in plain English. Every endpoint needs a signed-in user unless it opts out. The cookie is `SameSite=Strict` and unreadable to scripts, so other sites can't send requests as the user.

## Consequences

- An event's class name is saved with it, so event classes in `BudgetLedger.Domain.Events` can't be renamed without telling Marten the old name.
- Email addresses aren't confirmed, because that needs an email service. Sign-up says when an email already has an account.
- "Today" is Melbourne's date for everybody.
- Nobody can be removed from a household yet.
