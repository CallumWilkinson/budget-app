# CLAUDE.md

Rules for any agent working in this repository. Read `docs/spec.md` for scope and `docs/adr/` for past decisions.

## The owner

Callum runs this project from his phone and does not read code. Quality comes from automated gates, not human review. Explain results in plain English, without code, when talking to him.

## Architecture

- Event-sourced with Marten on PostgreSQL; CQRS.
- Layers depend inwards only: `Api -> Infrastructure -> Application -> Domain`.
- Domain has no framework dependencies.
- Write the least code that works: reuse the standard library and platform features before adding a package or an abstraction. No MediatR or AutoMapper.

## Secrets

Never commit secrets, tokens, connection strings for real environments, or `.env` files.
