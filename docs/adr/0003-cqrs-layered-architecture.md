# 3. CQRS with inward-pointing layers

- Status: Accepted
- Date: 2026-12-19

## Context

The code must stay easy to change and to review automatically. Agents drift toward tangled dependencies unless rules are enforced.

## Decision

Split the backend into four projects with dependencies pointing inwards only:

- **Domain:** events, aggregates and value objects. No framework dependencies.
- **Application:** commands and queries (CQRS) as plain handler classes. No mediator library.
- **Infrastructure:** PostgreSQL, Marten, health checks.
- **Api:** ASP.NET Core minimal API endpoints and composition root.

NetArchTest architecture tests fail the build if a layer depends on an outer layer or the Domain takes a framework dependency.

## Consequences

Business rules are testable without a database, which keeps mutation testing fast. Plain handlers mean a little wiring in `Program.cs` instead of a library.
