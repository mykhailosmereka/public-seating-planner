# Events (Supporting context)

Module: `SeatingPlanner.Modules.Events`; contract: `SeatingPlanner.Modules.Events.Contracts`. So far an `Event` has only an id and a name, and the only slices are `CreateEvent`, `GetEvent` and `GetEvents`; date, location, owner, status, archive, duplicate and delete are still to come (`docs/architecture-map.md` § Module inventory).

## Why this context
Which occasions are planned, and their lifecycle. The event is the shared parent of the attendee list and the seating plans, and every context needs its owner and status. Its name and location are confidential, and may be personal data (people's names, a home address). It holds no attendee data.

## Vocabulary
- **Event**: an occasion with name, date, location, owner and status; the name is unique per owner.
- **Owner**: the account that created the event.
- **Archive**: makes an event read-only everywhere; it still counts toward the limit.
- **Duplicate**: creates a new event from an existing one.
- **Copy options**: what a duplicate takes along: attendees, groups and rules, seating plans with tables.

## Publishes
- `EventDuplicated` (source event, new event, copy options)
- `EventDeleted`
- `EventLimitReached` (no consumer yet)

## Listens to
- `AccountDeleted` (deletes all the account's events)

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
