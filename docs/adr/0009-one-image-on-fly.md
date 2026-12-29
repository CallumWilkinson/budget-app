# 9. One image on Fly.io, and what a public address needs

- Status: Superseded by [ADR 0011](0011-a-browser-edition-without-a-server.md) for putting the app online; the image is still used with Docker, without the Fly.io header
- Date: 2026-12-23

## Context

Milestone 4 puts the app on the internet, as cheaply as possible. The app then restarts often, sits behind Fly.io's proxy and can be reached by anybody.

## Decision

**One image holds the whole app.** The API also serves the web pages, so there is one thing to deploy and pay for. On Callum's computer and in CI, nginx only stands in for Fly.io's proxy, so the end-to-end tests use the same image that is deployed.

**The keys that protect sign-in cookies are kept in PostgreSQL.** Fly.io stops the app when nobody is using it. Keys kept on the machine would be lost each time, and everybody would be signed out.

**Each home gets 30 sign-ins or sign-ups a minute.** Checking a password is slow on purpose, so a flood of them would stop a small server. The visitor's address comes from the `Fly-Client-IP` header, which is only believed on Fly.io. An IPv6 home counts as one address. This comes on top of the lock after 5 wrong passwords.

**Browsers are told to be strict.** The pages may only load scripts, styles and data from the app itself, can't be shown inside another site, and are only used over HTTPS.

**Singapore, not Sydney.** Fly.io is [closing Sydney in early 2027](https://community.fly.io/t/2027-region-consolidation/29308) and moving what runs there to Singapore.

## Consequences

- The first visit after a quiet spell waits a few seconds for the app to start.
- The cookie keys are stored unencrypted. Whoever can read the database could sign in as anybody, but they could already read every budget.
- Anybody who finds the address can sign up. They get their own empty household and can't see anybody else's.
