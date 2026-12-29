# 7. One ledger, and the money rules it enforces

- Status: Accepted
- Date: 2026-12-23

## Context

The spec leaves some money rules open. Callum asked on 2026-12-23 for the milestones to go ahead without stopping for approval, so these are the ones the Milestone 1 plan recommended.

ADR 0002 names accounts, categories and monthly budgets as separate aggregates. The most important rule reaches across all three: money in accounts = money in envelopes + unassigned money. Whether you can assign $50 depends on every account and every other envelope. With separate aggregates, two requests at the same moment could each pass their own check and spend the same $50.

## Decision

**One aggregate.** `Ledger` holds the household's accounts, envelopes (the spec's categories) and monthly budgets, and has one stream of events. Changes to it wait for each other.

**Every change is a posting.** Each event that touches money becomes one or two postings to an account or an envelope. All balances are sums of postings, so nothing is stored twice and nothing can drift apart.

**The money rules:**

1. Leftover money stays in its envelope next month, and so does a shortfall.
2. Overspending an envelope is allowed, because the purchase has already happened. Assigning, moving or taking back money that isn't there is refused.
3. "There" includes later months: money that a later month already relies on can't be used twice, and pay can't be assigned in a month before it arrived.
4. A credit card is an account that can go below zero. Money owed when it is added reduces unassigned money.
5. A mistake is undone and recorded again, in one step when an entry is fixed. The history keeps both.
6. Entries can't be in the future, or older than their account, because the opening balance already includes everything before it. Budgets can be set up to 12 months ahead.
7. An account closes, and an envelope is archived, only at $0, this month and in every later month it is budgeted for. Entries in them can't be undone afterwards, so they stay at $0. Either can be brought back later, unless its name was taken.
8. A monthly goal is only a wish: it is compared with what was put in that month, and no money moves until somebody assigns it. Money left over from last month doesn't count towards it. A goal to have an amount by the end of some month does count what is already there, and asks for an equal share of the rest in each month that is left. What is spent or refunded this month counts from the next one. Once that month has passed it asks for nothing.
9. A regular bill is only a reminder. Saying it was paid records ordinary spending, or income when it has no envelope (such as pay), and moves the bill to its next date, once for each date it is due. Undoing that spending doesn't bring the date back, because the bill may since have moved on.
10. Only a budget that started as example money can be emptied. The history stays, so looking back to an earlier day still shows it.

## Consequences

- The main rule can't be broken by two people using the app at once: the second request is checked against the result of the first.
- Every change replays the household's whole history. That is fast for one household's few thousand entries a year; a Marten snapshot is the next step if it ever isn't.
- When an account doesn't match the bank, the app records the difference today as a correction. It comes out of unassigned money, or adds to it, and can be undone. A correction may stand for many of the bank's lines, so importing lines from before it warns about them and leaves them out unless they are chosen.
- A bank file says what came in and went out, but not what was there. The budget asks for the balance after the file's last day, and records what was there before its first day as a correction dated the day before. It then assigns what each month spent, oldest month first, as far as the money goes. What was assigned after a month counts as covering that month first, so nothing is covered twice. What a credit card owes stays overspent.
- Random tests compare the ledger with a separate, simpler calculator after every step.
