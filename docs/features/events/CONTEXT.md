---
status: Living
updated_at: "2026-12-12"
---

# Domain Context — events

<!--
CONTEXT.md is the domain glossary — not a PRD and not a scratch pad. NO implementation
detail here (no datastore/broker/framework names, no API contracts) — only domain words
and the boundaries between them. Implementation choices live in the SAD and ADRs;
behaviour lives in PRD.md.

Terms get fixed inline, the moment they surface in an interview / PRD / review — never
batched «I'll consolidate later». Empty H2 → prune before commit; keep only the sections
that carry real content. ## Glossary is mandatory; the other two are optional.
-->

## Glossary

<!-- One line per term: name · one-sentence canonical definition · one-sentence boundary
     (what it is NOT / the concept it gets confused with). Alphabetical once there are a few. -->
- account — one signed-in person's identity in SeatingPlanner, which owns their events and on whose tier the event limit depends. NOT the owner (an account in relation to one event it created) and NOT an attendee (a person on an event's guest list, who has no account).
- access verdict — Events' answer to another context asking whether an account may read or change one event: allowed, not found, or read-only; not found covers an event that is not the account's, was deleted, or never existed, so the answer never reveals which. NOT a permission or role the account holds (nothing is stored or granted), and NOT the event limit (which decides whether a new event may be created, not access to an existing one).
- archive — to move an event into its final, read-only state for good: its attendee list and seating plans can still be viewed, duplicated or deleted, but never changed, and it still counts toward the owner's event limit. NOT delete (or a hidden soft delete): an archived event stays visible and keeps its data and its place in the limit; only delete removes it and frees that place.
- delete — to remove an event, active or archived, for good, together with its attendee list, seating plans, share links and suggestions, which frees its place in the owner's event limit. NOT archive (or a soft delete): archiving keeps the event visible, read-only and counted in the limit, while nothing can be restored after a delete (no trash, no undo).
- duplicate — to create a new, active event, which the owner names, from an existing one (active or archived), copying only what the owner chooses: attendees, their groups and rules, and seating plans with tables but no seat assignments. NOT a linked copy or a template: the new event is independent, and later changes to either event never reach the other.
- event — an occasion one account owns and plans seating for (a wedding, dinner, gala or conference), with a name and, once the owner knows them, a single calendar date and a location, and the parent of its attendee list and seating plans. NOT a domain or integration event (a record that something happened, such as `EventDeleted`, that one module publishes for others to react to).
- event hub — the owner's home screen for one event: it shows the event's name, date and location and an entry point for each part of planning (attendees, seating plans), with parts not built yet marked as coming soon. NOT a separate record or an owner of data: the hub only shows what the event and other contexts hold, and has nothing of its own to save or delete.
- event limit — the most events one account may own at the same time, active and archived together (1 on the Free tier); creating an event over it is refused, and deleting an event frees its place. NOT a cap on events ever created (deleting and creating again is allowed), and NOT the attendee limit (attendees per event).
- next steps — (not built yet; deferred in the events PRD) a short checklist on the event hub of what the owner still has to do to plan the event (add its date and location, add attendees, build a seating plan), each step ticked automatically when the event's current state shows it is done. NOT a to-do list the owner edits or ticks by hand: a step is never stored, so clearing the date unticks it again.
- owner — the account that created an event and the only account that can see or change it; for any other account the event does not exist. NOT the host or an attendee of the occasion (a person on the guest list); the owner is the account planning it, who need not attend.

