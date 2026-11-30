# Seating Plans (Core context)

Not built yet: this folder holds only this README until the module is created.

## Why this context
Where everyone sits, and who may look at it. Layout, seat assignments, broken-rule checks and share links change the same state and always occur together, so they form one context. It works with or without the Seating Assistant.

## Vocabulary
- **Seating plan**: one arrangement of tables and seats for an event ("plan"); an event can have several.
- **Table**: round or rectangular, placed and rotated on a free canvas, with numbered seats.
- **Assignment**: an attendee in a seat; at most one attendee per seat and one seat per attendee per plan.
- **Broken rule**: a strict constraint (couple or rule) the current assignments violate.
- **Share link**: unguessable token that shows the live plan read-only, without signing in.

## Publishes
- `SeatingPlanDeleted`
- `SeatingLimitReached` (no consumer yet)

## Listens to
- `EventDuplicated` (copies plans and tables)
- `EventDeleted`
- `AttendeeRemoved`
- group and rule events from Attendees
- `SuggestionAccepted`

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
