---
status: Accepted
owner: "Mykhailo Smereka"
reviewers: []
updated_at: "2026-12-13"
feature_size: M
stage: "04-05"
ticket: ""
---

# 0010 — Enforce a fixed event limit of 1 inside Events under an advisory lock until Subscriptions exists

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** Mykhailo Smereka (architecture-design walk for `events`)

## Context

The Free tier allows 1 event per account, archived included (`SPEC.md` § Free tier limits). Project [ADR-0008](../../../adr/0008-enforce-limits-in-owning-context.md) says each context enforces its limits under a PostgreSQL advisory lock, but only once Subscriptions exists, with no hard-coded placeholder before then. The events PRD overrides that (§1 "Decision override: the event limit is fixed at 1 inside Events until Subscriptions exists") to keep the limit live at release, and leaves amending ADR-0008 to this stage (PRD §8 OQ #2). Two creates at the same moment must not both succeed (AC-20).

## Decision drivers

- Event limit under concurrency: 0 accounts over the limit (PRD §6 NFR; AC-19, AC-20).
- The limit is stated before the account enters anything (AC-18).
- Reading the limit from Subscriptions is a non-goal of this feature (PRD §3).
- When Subscriptions arrives, the change should be local to one place.

## Considered options

1. **Constant behind an internal provider + advisory lock** — ADR-0008's mechanism with the limit value fixed at 1 in one place inside Events.
2. **Unique index on `OwnerId`** — the database refuses a second event per owner; no locking code, but the number 1 is built into the schema.

(Count-then-insert without a lock was not considered: it breaks the 0-over-limit NFR under a double click.)

## Decision outcome

**Chosen:** option 1. It keeps ADR-0008's mechanism, so moving the value to `Subscriptions.Contracts` later replaces one class and no schema.

- An internal `IEventLimit` in the Events module returns the limit for an account; its only implementation returns 1. Nothing outside Events sees it.
- `CreateEvent` opens a transaction, takes `pg_advisory_xact_lock` on the owner's id hashed to a `bigint`, counts the owner's events, and inserts only when under the limit. Over the limit → 409 ProblemDetails with the event-limit message (AC-19, AC-20) and `EventLimitReached` published after the transaction (no consumer yet, per `docs/bc-map.md`).
- The event-list response carries the limit and the owner's current count, so the SPA shows create as unavailable before anything is entered (AC-18).
- Delete frees the place at once: the count is of events held now (glossary "event limit").
- Project ADR-0008 gets an amendment note pointing here; its "no limit until Subscriptions" rule no longer applies to events.

## Consequences

**Positive**
- Exact limit under races; only creates by the same owner wait for each other.
- One class to replace when Subscriptions lands.

**Negative**
- A hard-coded limit value now exists, which ADR-0008 wanted to avoid; it must be removed when Subscriptions exists (§11 debt).
- Lock keys are a hash of a UUID; a collision only makes two owners' creates wait for each other, never breaks the count.

**Neutral**
- Duplicate (later) is a create and goes through the same lock and count.

## Links

- PRD: [[../PRD.md]] (§1 override, §3 non-goals, AC-18–AC-20, §6 NFR, §8 OQ #2)
- SAD: [[../sad.md]] §4
- Related ADR: project [ADR-0008](../../../adr/0008-enforce-limits-in-owning-context.md) (amended by this ADR), [ADR-0004](../../../adr/0004-schema-per-module-ef-core.md)
