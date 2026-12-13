---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-12-01"
stage: "00"
ticket: ""
---

# 0008 — Each context enforces its own tier limits under a PostgreSQL advisory lock, once Subscriptions exists

- **Status:** Accepted
- **Date:** 2026-12-01
- **Deciders:** project owner

## Context

`docs/bc-map.md` § Subscriptions: each context counts its own data and compares it with the limits it reads from Subscriptions (events per account, attendees per event, plans, tables and seats). Subscriptions doesn't exist yet. A plain "count, then insert" can be beaten by two requests at once (two CSV imports into one event).

## Decision drivers

- Limits are commercial rules owned by Subscriptions. No other context hard-codes them.
- A limit must hold under concurrent requests.
- No extra infrastructure.

## Considered options

1. **Advisory lock + count.** The slice opens a transaction, takes `pg_advisory_xact_lock` on the counted scope's id (owner for events, event for attendees, plan for tables), counts, compares with the limit and inserts.
2. **Best effort.** Count, then insert; a rare race may go over the limit.
3. **Counter row.** A per-scope counter updated with a row lock or a check constraint.

## Decision outcome

**Chosen:** option 1.
- Limits come only from `Subscriptions.Contracts`. **Until it exists, no limit is enforced**, and none is hard-coded as a placeholder.
- Every slice that adds counted items (create, import, add) takes the lock on its scope before counting. Over the limit → 409 ProblemDetails, plus the context's `*LimitReached` event.
- Copies made by `EventDuplicated` handlers are not checked: the source was within the same limit.

Option 2 lets a free tier go over its limit. Option 3 adds a table per limit that has to be kept equal to the real count.

## Consequences

**Positive**
- Exact limits; only writes to the same scope wait for each other.
- When Subscriptions arrives, there is no placeholder constant to find and replace.

**Negative**
- Until Subscriptions lands, the Free-tier limits are not enforced at all.
- Lock keys must be stable: the scope's UUID is hashed to a `bigint`.

**Neutral**
- AI credits are the exception: Subscriptions counts them itself (bc-map).

## Links

- `docs/bc-map.md` § Subscriptions; ADR-0004; `.claude/rules/events.md`, `.claude/rules/attendees.md`

## Amendments

- 2026-12-13 — Events enforces a fixed event limit of 1 before Subscriptions exists, with this ADR's advisory-lock mechanism; the "no limit until Subscriptions" rule no longer applies to events. See [events ADR-0010](../features/events/adr/0010-fixed-event-limit-in-events-under-advisory-lock.md). Other contexts' limits are unchanged.
