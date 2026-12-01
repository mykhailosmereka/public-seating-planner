---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-12-01"
stage: "00"
ticket: ""
---

# 0007 — Other contexts ask Events for an access verdict before reading or changing an event's data

- **Status:** Accepted
- **Date:** 2026-12-01
- **Deciders:** project owner

## Context

Every other context keeps data per event: Attendees, Seating Plans and Seating Assistant. `docs/bc-map.md` says only the owner can see or change an event and that archived events are read-only everywhere. Both rules belong to Events, but every other context must apply them before it touches its own data. Today `GetAttendees` checks neither: an unknown event returns an empty page.

## Decision drivers

- The owner and archive rules must hold at the moment of the write. An archived event must never stay writable.
- One place for the rules: workspaces and team members (stretch) will change who may access an event.
- Event ids must not reveal which events exist.
- The in-memory event channel can lose events (ADR-0003).

## Considered options

1. **Synchronous verdict query.** `Events.Contracts` exposes `IEventAccess.CheckAsync(eventId, accountId, EventAccessMode.Read | Write)`, which returns `EventAccessResult` (`Allowed`, `NotFound`, `ReadOnly`).
2. **Synchronous data query.** Events returns the owner and status; each caller decides.
3. **Local copy.** Events publishes `EventCreated` / `EventArchived`, and each context keeps its own table of owners and statuses.

## Decision outcome

**Chosen:** option 1.
- Every slice in another context that reads or writes data of an event calls `CheckAsync` first, with the account from `ICurrentAccount`.
- `NotFound` (no such event, or owned by someone else) → 404. `ReadOnly` (archived, `Write` mode) → 409 ProblemDetails. Nothing is changed in either case.
- Events implements the interface `internal sealed` with an `AsNoTracking` primary-key lookup. Its own slices apply the same rules.

Option 2 copies the rules into every caller, so a new access rule (team members) means changing every context. Option 3 is eventually consistent, and a lost `EventArchived` would leave an archived event writable for good. It also publishes events that bc-map keeps internal.

## Consequences

**Positive**
- Owner and archive rules live in Events only. Callers just map three results to HTTP.
- Not-found and not-yours look the same, so event ids don't leak.
- Consumers' tests use a hand-written fake `IEventAccess`.

**Negative**
- One extra in-process query per request in the other contexts.
- Accepted race: an event archived while another context's write is in progress can let that one write through. Archiving is rare and done by one user, so there is no lock.

**Neutral**
- If Events becomes a separate service, the contract becomes a network call.

## Links

- `docs/bc-map.md` § Events; ADR-0002 (contracts), ADR-0003 (event loss), ADR-0005 (`ICurrentAccount`); `.claude/rules/events.md`
