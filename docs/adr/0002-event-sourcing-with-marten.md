# 2. Event sourcing with Marten on PostgreSQL

- Status: Accepted, but changed in two places: accounts, categories and monthly budgets are now one aggregate ([ADR 0007](0007-one-ledger-and-the-money-rules.md)), and balances come from replaying the events instead of a projection ([ADR 0008](0008-saving-and-signing-in.md))
- Date: 2026-12-19

## Context

Envelope budgeting is a history of facts: money arrives, gets assigned to categories, gets spent and moved. Milestone 4 needs an "as of" view of any past date and a spending report. A single PostgreSQL database keeps hosting simple and cheap.

## Decision

Store state as events in Marten's event store on PostgreSQL. Aggregates (accounts, categories, monthly budgets) are rebuilt from their events; read models are Marten projections. Money is stored as whole cents in a `Money` value type, never floating point.

## Consequences

- History is never lost, so "as of" views and reports come from replaying events.
- Event schemas need care: events are immutable, so changes are additive or versioned.
- Marten wiring arrives in Milestone 2. Milestone 0 only proves PostgreSQL connectivity through the health check.
