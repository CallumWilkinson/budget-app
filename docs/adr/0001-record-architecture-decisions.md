# 1. Record architecture decisions

- Status: Accepted
- Date: 2026-12-19

## Context

AI agents build this project in short-lived threads. A later thread can't see why an earlier one chose something, and the owner doesn't review changes line by line.

## Decision

Record each significant decision as a short Architecture Decision Record (ADR) in `docs/adr/`, numbered in order, using Context / Decision / Consequences. Superseded ADRs stay, marked as superseded.

## Consequences

Agents read `docs/adr/` before changing architecture. Reversing a decision means writing a new ADR, which makes the change visible in a PR.
