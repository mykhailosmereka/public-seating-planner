# Attendees (Supporting context)

Module: `SeatingPlanner.Modules.Attendees`; contract: `SeatingPlanner.Modules.Attendees.Contracts`. So far an `Attendee` has only an id, event id, full name and creation time, and the only slice is `GetAttendees` (paged, sorted list); notes, add/edit/remove, groups, rules and CSV import are still to come (`docs/architecture-map.md` § Module inventory).

## Why this context
Who attends and how they relate to each other. One attendee list, with its groups and rules, is shared by every seating plan of an event.

## Vocabulary
- **Attendee**: a person at one event (full name, notes). Never "guest" in code.
- **Group**: named set of attendees: a couple (strict) or family, friends, colleagues (preferences).
- **Couple**: a group of exactly two who must sit in neighbouring seats.
- **Rule**: a strict constraint between two attendees: `NextTo`, `SameTable` or `Apart`.
- **Import**: CSV import of attendees: all rows or none.

## Publishes
- `AttendeeRemoved`
- `GroupCreated`, `AttendeeAddedToGroup`, `AttendeeRemovedFromGroup`, `GroupDisbanded`
- `RuleAdded`, `RuleRemoved`
- `AttendeeLimitReached` (no consumer yet)

## Listens to
- `EventDuplicated` (copies attendees, groups and rules)
- `EventDeleted`

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
