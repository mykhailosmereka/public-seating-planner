---
status: Approved
owner: "Mykhailo Smereka"
reviewers: ["Tech Lead", "Security Lead"]
updated_at: "2026-12-12"
feature_size: "M"
stage: "03"
ticket: ""
---

# PRD — events

> **Inputs (required):** [idea-brief](./idea-brief.md) · [CONTEXT](./CONTEXT.md)
> **Reference module:** N/A — no reference module read; the existing Events stub is known from the architecture map.
> **External context channels used:** architecture-map: [`docs/architecture-map.md`](../../architecture-map.md) · Project docs: [`docs/bc-map.md` § Events](../../bc-map.md#events), [`SPEC.md`](../../../SPEC.md) AC-3–AC-5, [ADR-0007](../../adr/0007-event-access-verdict.md), [ADR-0008](../../adr/0008-enforce-limits-in-owning-context.md)

**Baseline idea (verbatim):** "An account creates an event with just a name and becomes its owner; the date and location are added once known. The owner sees a list of their events, edits or deletes them, and opens an event's hub with next steps. Deleting an event removes everything planned for it."

## 1. Context

An account can do nothing useful in SeatingPlanner without an event: the attendee list, seating plans and the Seating Assistant all belong to one. Today the event is a stub with only a name. It has no owner, date or location, and there are no screens for it, so no host can start planning and no other context has a real parent to build on. The primary users are one-off hosts (a wedding, a birthday, a dinner) who create one event, care most about starting fast, and often don't know the date or location yet when they sign up. Professional planners with many events come later.

Events comes first because it unblocks the rest of the MVP: Attendees, Seating Plans and the Seating Assistant all attach to an owned event, and none of them can be built properly against a stub. There is no external deadline; the pressure is internal sequencing inside the ~2-month MVP.

Committed approach (idea-brief §13): **Approach C — Name-First, Fill-In-Later.** An account with no events lands straight in create, where only the name is required; the date and location are added when known. The event hub shows the event's details, with entry points for the parts not built yet (attendees, seating plans) marked as coming soon. The brief's next-steps checklist on the hub is deferred (§3); until then, "Date not set" and "Location not set" in the list and hub are the only prompt to fill in missing details. The cost is that an event may lack a date or location, so the list and every later context must handle incomplete events.

Traceability and decisions:
- Domain rules come from `docs/bc-map.md` § Events: owner-only access (any other account sees no such event), names unique per owner (trimmed, case-insensitive), one calendar date with no time, past dates allowed, delete removes the event for good and the other contexts delete their data for it. Other contexts ask Events whether an account may see or change an event (ADR-0007).
- The architecture map records the current stub (create with a name check, get, list; no owner) and that no context publishes or handles a notification yet.
- **Delete clean-up in other contexts (AC-15):** Attendees, Seating Plans and the Seating Assistant aren't built yet. In this feature Events announces every deletion to the other contexts; each of those contexts' own features must remove its data for the deleted event to satisfy AC-15.
- **Stale saves of event details are refused** (author, changed during architecture-design; SAD §1 and §8): when the owner edits one event in two places, a save based on details that changed since they were opened is refused, nothing is saved, and the owner is shown the latest details. This follows the repo convention that concurrently edited items refuse stale saves (project ADR-0004).
- **Decision override: next-steps checklist deferred, against idea-brief §13 locked-in pointer** — rationale (author): next steps are non-goals for now; the coming-soon entry points on the hub mitigate the brief's §10 "empty-hub dead end" risk.
- **Decision override: the brief's §10 "incomplete events stay incomplete" risk goes unmeasured** (KPI dropped) — rationale (author): dates are optional by design.
- **Decision override: the event limit is fixed at 1 inside Events until Subscriptions exists** — overrides ADR-0008 ("until Subscriptions exists, no limit is enforced, and none is hard-coded as a placeholder"). Rationale (author, 2026-12-12): keep the limit live at release, the brief's "limit up front" differentiator (§6), without building Subscriptions in this feature. ADR-0008 must be amended (§8).

## 2. Goals

- A host goes from an empty account to an owned event by giving only its name, without being blocked by details they don't know yet.
- The owner always knows where each event stands: the list and the hub show which details are still missing, and the hub shows where attendees and seating plans will be planned.
- Events become a real, private parent for the other contexts: only the owner can reach an event, every other context gets the same answer about access, and deleting an event takes everything planned for it along.
- The Free tier's event limit is stated before the owner tries to go over it, and holds even when two creates happen at the same moment.

## 3. Non-goals

- Archive (moving an event to a read-only final state) — a separate feature later (idea-brief §6); this feature has no archived events.
- Duplicate with copy options — later, once Attendees and Seating Plans exist to be copied (idea-brief §6).
- Paid tiers, upgrade flows, reading the limit from Subscriptions, and more than one event on the Free tier — no billing in the MVP; the limit is fixed at 1 for now (idea-brief §6, §1 override).
- Occasion types and tailored onboarding — parked Approach B: a new concept that would delay the contexts Events unblocks (idea-brief §6, §14).
- Attendees, seating plans and their screens — the hub shows only coming-soon entry points for them (idea-brief §6).
- Next steps (the hub's derived checklist of what is left to plan) — deferred by the author during the PRD walk ("Next steps are non-goals for now"); the hub keeps coming-soon entry points and the "not set" labels instead.
- Undo or restore after a delete — delete is final by definition (idea-brief §6, glossary "delete").
- Deleting an account's events when the account is deleted — the Accounts context doesn't exist yet (architecture map).

## 4. User stories

### US-01: Create an event by name
**As an** account
**I want** to create an event by giving only its name
**So that** I can start planning before the date or location is fixed

### US-02: Fill in details later
**As an** owner
**I want** to add, change or clear the event's name, date and location at any time
**So that** the event matches what I know as plans firm up

### US-03: See my events in order
**As an** owner
**I want** to see all my events with their date and location, or a clear "not set", in a predictable order
**So that** I can find the event I'm planning and spot what's missing

### US-04: Open the event hub
**As an** owner
**I want** to open an event's hub showing its name, date and location (or "not set"), with entry points for attendees and seating plans marked as coming soon
**So that** I have one place per event to plan from

### US-05: Delete an event for good
**As an** owner
**I want** to delete an event after an explicit confirmation that says what will be lost
**So that** it and everything planned for it are gone and its place in my event limit is free

### US-06: Land where I can act
**As an** account
**I want** to land on create when I have no events and on my event list otherwise
**So that** my first event takes under a minute and later visits start from my events

### US-07: Know the event limit up front
**As an** account at its event limit
**I want** to be told, before I enter anything, that I can't create another event and what I can do instead
**So that** I don't lose work to a refusal at the end

### US-08: Keep my events private
**As an** owner
**I want** my events to be invisible to every other account, and every other part of the product to get one answer about who may see them
**So that** the names and locations of my occasions never leak

## 5. Acceptance criteria

### AC-01 (US-01) — happy
**Given** an account with no events
**When** it creates an event giving only the name "Anna & Tom's wedding"
**Then** the system records the event with that account as its owner, no date and no location, and opens the event's hub

### AC-02 (US-01, US-02) — error
**Given** an account creating an event, or an owner renaming one
**When** the name is empty, or shorter than 3 or longer than 100 characters after leading and trailing spaces are removed
**Then** nothing is saved and the system shows next to the name that it must be 3 to 100 characters

### AC-03 (US-01, US-02) — domain invariant
**Given** an owner who already has an event named "Summer Gala"
**When** they create another event, or rename a different event, to " summer GALA "
**Then** nothing is saved and the system tells them they already have an event named "Summer Gala" (names are unique per owner, ignoring case and surrounding spaces)

### AC-03b (US-01) — domain invariant
**Given** another account already has an event named "Summer Gala"
**When** an account with no events creates an event named "Summer Gala"
**Then** the event is created; names only need to be unique among one owner's own events

### AC-04 (US-02) — happy
**Given** an owner whose event has no date and no location
**When** they set the date to 14 June 2027 and the location to "Lakeside Manor"
**Then** the hub and the list show that date and location

### AC-05 (US-02) — happy
**Given** an owner whose event has a date and a location
**When** they clear the date
**Then** the event is saved with no date and the list and hub show "Date not set" again

### AC-06 (US-02) — domain invariant
**Given** an owner editing an event
**When** they set a date that is already in the past
**Then** the date is accepted (an event can be planned after the fact or kept for records); the date is a single calendar day with no time of day

### AC-07 (US-02) — error
**Given** an owner editing an event
**When** they enter a location longer than 200 characters
**Then** nothing is saved and the system shows next to the location that it can be at most 200 characters

### AC-07b (US-02) — error
**Given** an owner who has saved 10 edits to their events in the last minute
**When** they save another edit
**Then** nothing is saved and the system tells them to try again shortly

### AC-08 (US-02) — error
**Given** an owner has the same event open in two places and saves a change in the first
**When** they save a different change in the second
**Then** the second save is refused as stale and nothing from it is saved; the second place tells them the event was changed elsewhere and shows the latest details, and both places show the same details once reopened

### AC-09 (US-03) — happy
**Given** an owner with five events: "Zoo trip" and "Book club" with no date, one on a date later this year, one next year, and one last year
**When** they open their event list
**Then** the list shows the undated events first ("Book club", then "Zoo trip"), then the upcoming events nearest date first, then past events most recent first; an event dated today counts as upcoming, and events on the same date are ordered by name

### AC-10 (US-03) — happy
**Given** an owner with an event that has a date but no location
**When** they open their event list
**Then** the event's row shows its date and "Location not set"

### AC-11 (US-04) — happy
**Given** an owner with an event that has no date and no location
**When** they open its hub
**Then** they see the name, "Date not set", "Location not set", and entry points for attendees and seating plans, both marked as coming soon

### AC-12 (US-05) — happy
**Given** an owner viewing their event "Summer Gala"
**When** they choose to delete it
**Then** a confirmation names the event, says its attendees, seating plans and share links are deleted for good and can't be restored, and asks them to type the event's name

### AC-13 (US-05) — happy
**Given** the delete confirmation for "Summer Gala" is open
**When** the owner types "Summer Gala" and confirms
**Then** the event disappears from their list, can no longer be opened, and its place in the event limit is free; the typed name matches when it differs only in case or surrounding spaces

### AC-14 (US-05) — error
**Given** the delete confirmation for "Summer Gala" is open
**When** the owner types anything other than the event's name
**Then** the delete can't be confirmed and the event stays as it is

### AC-15 (US-05) — cross-context
**Given** an event whose attendee list, seating plans, share links or suggestions exist in other contexts
**When** the owner deletes the event
**Then** that data is removed too, without the owner doing anything else, and a share link of the event no longer shows its plan

### AC-16 (US-06) — happy
**Given** an account that owns no events
**When** it opens the app
**Then** it lands on create, where only the name is required

### AC-17 (US-06) — happy
**Given** an account that owns at least one event
**When** it opens the app
**Then** it lands on its event list

### AC-18 (US-07) — domain invariant
**Given** an account on the Free tier that owns 1 event
**When** it views its event list
**Then** creating an event is shown as unavailable before anything is entered, with the reason: the Free tier allows 1 event, and deleting the existing event frees its place

### AC-19 (US-07) — domain invariant
**Given** an account on the Free tier that owns 1 event
**When** it tries to create another event anyway (for example from a page left open)
**Then** nothing is saved and the system tells it the Free tier allows 1 event

### AC-20 (US-07) — domain invariant
**Given** an account with no events
**When** it submits two creates at the same moment (a double click, or two tabs)
**Then** exactly one event is created and the other create is refused with the event-limit message

### AC-21 (US-08) — authorization
**Given** an event owned by another account, or an event that has been deleted
**When** an account opens it by link, or tries to change or delete it
**Then** the system shows that the event was not found, exactly as for an event that never existed, and changes nothing

### AC-22 (US-08) — cross-context
**Given** an event owned by account A
**When** another part of the product asks whether account B may see or change that event
**Then** Events answers that the event does not exist for B (the same answer as for an event that never existed or was deleted), and that A may see and change it

## 6. Non-functional requirements

| Aspect | Target | Measurement |
|---|---|---|
| Latency p95, create / edit / delete an event (server) | ≤ 300 ms | server request-duration metric per operation |
| Latency p95, event list and hub (server) | ≤ 200 ms for an owner with up to 50 events | server request-duration metric per operation |
| Time to interactive, create screen (first visit) | ≤ 2 s on a mid-range phone over 4G | lab run in CI or before release |
| Event limit under concurrency | 0 accounts over the limit; 0 owners with two events of the same name | automated concurrency test on every build + a periodic count in production |
| Delete completeness | other contexts' data for a deleted event gone within 1 min in ≥ 99.9% of deletes | periodic check for data whose event no longer exists |
| Accessibility | create, edit, delete and hub flows fully keyboard-operable; 0 critical automated accessibility violations | automated accessibility check in CI |

## 6.1 Security / privacy

- **Data classification:** confidential — event names and locations can identify private people and places (a couple's names, a home address).
- **Personal data touched:** event name (free text, may contain people's names; low–medium sensitivity), location (free text, may be a home address; medium), date (low). The owner link ties all three to an account.
- **AuthZ/AuthN impact:** every event action requires a signed-in account. The owner is always the signed-in account that created the event, never a value the client supplies. Every read and change is allowed only to the owner; Events offers other contexts one verdict for "may this account see / change this event" (ADR-0007).
- **Abuse cases:**
  - Cross-account access by guessing or sharing an event link: deny by hiding existence — "not found", identical to a never-existing event, so event ids reveal nothing.
  - Leak through other contexts (attendees, plans) of another owner's event: once each context adopts Events' access answer (AC-22), it asks Events first and gets "not found".
  - Script or markup injection through the name or location: always shown as plain text, never interpreted, on every screen.
  - Spam-create: the event limit (1) caps creates; edits limited to 10 per minute per account; over that, the edit is refused with a message to try again shortly.
  - Known gap — another account's attendee list: the existing attendee list doesn't ask Events yet, so any account can read the attendees of any event until the Attendees feature adopts the access answer (AC-22). Accepted for this feature (author's scoping choice).
  - Delete-to-reset (create, use, delete, repeat on the Free tier): accepted — the limit counts events held now, by definition (glossary "event limit").
- **Security review:** Required — a new ownership boundary and the first personal data (names, locations) in Events.

## 7. Metrics / KPIs

- **Median time from an account's first sign-in to its first event created** — baseline: no path today, target: ≤ 1 min within 30 days of launch. Measurement plan: once Accounts records each account's first sign-in, from that moment to the event's creation; until then, from the account's first visit to the app to the event's creation.
- **Share of new accounts that create an event in their first session** — baseline: 0, target: ≥ 80% within 30 days of launch.
- **Share of create attempts refused for an invalid or duplicate name** — baseline: none, target: ≤ 10% within 30 days of launch.
- **Support requests about an event deleted by mistake** — baseline: 0, target: 0 per month.

## 8. Open questions

- [ ] How does delete guarantee that other contexts' data is gone if a deletion notification is lost (privacy)? Default now: accept the loss risk of in-flight notifications (ADR-0003). — owner: Mykhailo Smereka, due: architecture-design
- [ ] Amend ADR-0008 to allow a fixed event limit of 1 in Events until Subscriptions exists? Default now: the fixed limit (§1 override). — owner: Mykhailo Smereka, due: architecture-design
