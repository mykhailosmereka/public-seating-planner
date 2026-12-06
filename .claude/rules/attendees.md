---
paths:
  - "src/SeatingPlanner.Modules.Attendees/**"
  - "src/SeatingPlanner.Modules.Attendees.Contracts/**"
  - "tests/SeatingPlanner.Modules.Attendees.Tests/**"
  - "src/frontend/apps/web/src/features/attendees/**"
---
# Attendees context
Before changing this context, read [`docs/bc-map.md` § Attendees](../../docs/bc-map.md#attendees) (the domain rules, including personal data), [ADR-0007](../../docs/adr/0007-event-access-verdict.md) (event access) and [ADR-0008](../../docs/adr/0008-enforce-limits-in-owning-context.md) (limits). This file says only how to code them here.

- Call `IEventAccess.CheckAsync` first in every slice. Until it exists, `GetAttendees` keeps returning an empty page for an unknown event.
- Rule: the domain factory stores its two attendees in a fixed order (`AttendeeAId < AttendeeBId`), with a unique index on `(EventId, Kind, AttendeeAId, AttendeeBId)`. Map `23505` to 400. Same-event membership is checked in the handler (400).
- Removing an attendee is one transaction (memberships, rules, couple disband). Publish the events after `SaveChangesAsync`.
- Personal data: logs, traces, exceptions and ProblemDetails carry ids only; the frontend doesn't `console.log` names or notes either. The dev seed uses obviously fake names.
- `EventDeleted` handler: `ExecuteDeleteAsync` on attendees, groups and rules of the event; publishes nothing.
- `EventDuplicated` handler: one transaction, new UUIDv7 ids, an old→new id map for groups and rules. Skip if the new event already has attendees. No limit check and no per-attendee events.
- CSV import: one transaction; errors are a `ValidationProblem` keyed by row number.

## Frontend (`features/attendees`)
- Components take `eventId` as a prop and never load the event; the page decides "not found" (ADR-0006). Show conflicts from the API; don't compute them in the browser.

## Tests
- A fake `IEventAccess`: `NotFound` → 404, `ReadOnly` → 409 on writes, nothing saved.
- Couple: ≠2 members on create, a third member, and disbanding on removal. Rule: the same attendee twice, the reversed order hitting the index, an attendee from another event.
- Removal: everything gone in one transaction, the expected events published.
- Handlers handled twice give the same result. `EventDuplicated` keeps groups and rules pointing at the new ids.
- Import: one bad row → nothing saved; the error has the row number and no row content.
