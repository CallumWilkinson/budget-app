# 3. CQRS with inward-pointing layers

- Status: Accepted
- Date: 2026-12-19

## Context

The code must stay easy to change and to review automatically. Agents drift toward tangled dependencies unless rules are enforced.

## Decision

Split the backend into four projects with dependencies pointing inwards only:

- **Domain:** events, aggregates and value objects. No framework dependencies.
- **Application:** commands and queries (CQRS) as plain handler classes, and the one list of addresses that says which request runs which of them. No mediator library.
- **Infrastructure:** PostgreSQL, Marten, health checks.
- **Api:** ASP.NET Core composition root. It answers the list from Application as minimal API endpoints, and has its own only for the server itself: signing in, who shares a budget, the app's name and currency, and its health.

The edition without a server ([ADR 0011](0011-a-browser-edition-without-a-server.md)) and the Windows app later added three projects. **Local** depends on Application and answers like the API. **Browser** is the outermost shell: it depends on Local and compiles it to WebAssembly. **Windows** is a window around the same pages and depends on none of the other projects ([ADR 0012](0012-a-windows-app-around-the-same-pages.md)).

NetArchTest architecture tests fail the build if a layer depends on an outer layer or the Domain takes a framework dependency. A test on the compiled Domain also fails the build if it uses the clock, the machine's time zone, randomness, files or floating point, because replaying the same events must always give the same balances. The Application layer passes in times and new IDs.

## Consequences

Business rules are testable without a database, which keeps mutation testing fast. Plain handlers mean a little wiring in `AppAddresses` instead of a library.
