---
paths:
  - "src/SeatingPlanner.Modules.Events/**"
  - "src/SeatingPlanner.Modules.Events.Contracts/**"
  - "tests/SeatingPlanner.Modules.Events.Tests/**"
  - "src/frontend/apps/web/src/features/events/**"
---
# Events context
Before changing this context, read [`docs/bc-map.md` § Events](../../docs/bc-map.md#events) (the domain rules), [ADR-0007](../../docs/adr/0007-event-access-verdict.md) (access verdict) and [ADR-0008](../../docs/adr/0008-enforce-limits-in-owning-context.md) (limits). This file says only how to code them here. The code at `197079b` is a stub (id and name only).

- Name: 3–100 characters after trimming. Unique index on `(OwnerId, lower(Name))`. Keep the handler check, and map `23505` from a race to the same 400 keyed `name`.
- `Date` is `DateOnly` (`date` column). `OwnerId` is set from `ICurrentAccount` on create and is never taken from the request.
- Every slice loads by id **and** owner (not yours → 404). Writes to an archived event → 409, except delete. `IEventAccess` (ADR-0007) reuses the same check, so Events has one implementation of it.
- In C#, the entity is `Event` and variables are `@event`. Only integration-event records get past-tense event names (`EventDeleted`).
- Delete: hard delete, then publish `EventDeleted`. Never touch other contexts' data. Duplicate: publish `EventDuplicated(SourceEventId, NewEventId, CopyOptions)`; `GroupsAndRules` without `Attendees` → 400.
- `AccountDeleted` handler: delete the account's events, then publish one `EventDeleted` each.

## Frontend (`features/events`)
- Show archived events read-only with their status visible. A 409 is shown as a message.

## Tests
- Every slice: another account's event → 404. Writes: archived → 409, nothing saved.
- Name: case and whitespace variants for the same owner → 400; another owner → allowed; a bypassed check → `23505` mapped to 400.
- `IEventAccess`: every result in both modes. Other modules' tests use a hand-written fake.
- `AccountDeleted` handled twice gives the same result.
