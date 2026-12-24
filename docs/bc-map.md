# Bounded Context Map (MVP)

Derived from an event storming session on 2026-11-28, based on `README.md`.
Items marked *(stretch)* are wanted but go into the MVP only if time allows.

## How the contexts are cut

1. Events are grouped by **responsibility**: one context answers one question about the domain.
2. Events that **change the same state and always occur together** belong to the same context.
   Events that are linked but change different state (for example, accepting a suggestion and seating attendees) may live in different contexts, connected by an integration event.

## How the contexts talk

The application is a modular monolith: all contexts run in one process, and each owns its data. A context never reads another context's tables; it uses that context's **public contract** in one of two ways:

- **Calls**: in-process calls on the provider's contract interfaces. Mostly queries, to read data when it is needed (always current; nothing is copied). The one command is reserving AI credits in Subscriptions.
- **Integration events**: published by one context, handled by others, to react to something that happened.

Integration events go through an in-memory `Channel<T>`: the publisher writes to the channel after saving, and a background service hands each event to the subscribed handlers.
- Known risk: events still in the channel are lost if the process stops; for example, an attendee removed just before a restart could stay seated.
- Planned: move to a transactional outbox in PostgreSQL, which delivers every saved event. Handlers are written to tolerate receiving an event twice, so the move doesn't change them.

The event transport is hand-written; no MediatR or MassTransit v9+ (see the license rules in `AGENTS.md`).

## Contexts at a glance

| Context | Kind | Responsibility | Vocabulary |
|---|---|---|---|
| Accounts | Generic | Who the users are | Account, Sign-up, *Workspace*, *Team member*, *Invitation* |
| Subscriptions | Generic | What a user's tier allows | Subscription, Tier, Limit, AI credit, *Upgrade*, *Downgrade* |
| Events | Supporting | Which occasions are planned, and their lifecycle | Event, Owner, Archive, Duplicate, Copy options |
| Attendees | Supporting | Who attends and how they relate to each other | Attendee, Attendee list, Notes, Group, Couple, Rule, Import |
| Seating Plans | Core | Where everyone sits, and who may look at it | Seating plan, Table, Seat, Assignment, Neighbour, Broken rule, Share link |
| Seating Assistant | Core | Proposing a seating automatically | Suggestion, Seating wishes, Solver, Generate, Accept, Reject, Discard |

*Italic* vocabulary belongs to stretch features.

External systems are integrated inside one context, behind an anti-corruption layer (ACL), and are not drawn in the maps:
- **Amazon Cognito** (sign-up and sign-in) inside Accounts.
- **Anthropic Claude API**, through a shared technical client (see [AI features](#ai-features)).
- *(stretch)* a payment provider inside Subscriptions.

## AI features

AI is a capability, not a responsibility, so there is no AI context. Each AI feature lives in the context whose question it answers: today, interpreting seating wishes in Seating Assistant; later, for example, reading a messy attendee list in Attendees.

Every AI feature follows the same rules:
- **Shared client:** calls go through a technical Claude client in `SeatingPlanner.Shared` (connection, retries, token and cost logging; no domain logic).
- **Own ACL:** the context owns its prompts and validates every answer against its own data before using it.
- **Deterministic code decides:** AI output is input to deterministic code (weights, proposals), never applied as it is.
- **Paid with credits:** the context reserves AI credits in Subscriptions before the call and consumes or releases them after.
- **Works without AI:** if the AI fails or the credits run out, the feature falls back to its deterministic path.

## Context map: integration events

Each arrow points from the publishing context to the consuming one and is labelled with the integration events it carries. Published events with no consumer yet (the limit events) are not drawn.

```mermaid
flowchart LR
    accounts["Accounts"]
    subs["Subscriptions"]
    events["Events"]
    attendees["Attendees"]
    seating["Seating Plans"]
    assistant["Seating Assistant"]

    accounts -->|"AccountRegistered<br/>AccountDeleted"| subs
    accounts -->|"AccountDeleted"| events

    events -->|"EventDuplicated<br/>EventDeleted"| attendees
    events -->|"EventDuplicated<br/>EventDeleted"| seating
    events -->|"EventDeleted"| assistant

    attendees -->|"AttendeeRemoved<br/>GroupCreated<br/>AttendeeAddedToGroup<br/>AttendeeRemovedFromGroup<br/>GroupDisbanded<br/>RuleAdded<br/>RuleRemoved"| seating

    seating -->|"SeatingPlanDeleted"| assistant
    assistant -->|"SuggestionAccepted"| seating
```

## Accounts

**Why a separate context:** an account is a local mirror of a Cognito identity. It changes only when someone signs up or leaves, and no other context needs more than an `AccountId`.
It is separate from Subscriptions because it changes different state: `AccountRegistered` is always followed by `SubscriptionStarted`, but an account never changes when a tier changes, and a tier changes (later, through billing) without touching the account.

**Contents**
- `Account`: id, Cognito subject id, email, display name.
- ACL over Cognito: a confirmed Cognito sign-up becomes `AccountRegistered`; Cognito identities never leave this context.
- *(stretch)* `Workspace`, `TeamMember`, `Invitation`.

**Events**
- Published: `AccountRegistered`, `AccountDeleted`
- *(stretch)* `WorkspaceCreated`, `TeamMemberInvited`, `InvitationAccepted`, `TeamMemberRemoved`

## Subscriptions

**Why a separate context:** tiers and limits are commercial rules. They change for business reasons (pricing, billing) independently of how seating works, and only this context knows which tier grants what. Each other context counts its own data and compares it with the limits it reads from here; AI credits are the exception, counted here because one pool is shared by all AI features.

**Contents**
- `Subscription`: account, tier (`Free`, later paid tiers), start date.
- Free tier limits:

  | Limit | Free | Enforced by |
  |---|---|---|
  | Events per account (archived ones included) | 1 | Events |
  | Attendees per event | 40 | Attendees |
  | Seating plans per event | 1 | Seating Plans |
  | Tables per plan | 5 | Seating Plans |
  | Seats per table | 12 | Seating Plans |
  | AI credits per calendar month, per account | 3 | Subscriptions |

- AI credits: one monthly pool per account, shared by all AI features. Each feature has a cost in credits, set here (interpreting seating wishes: 1 credit). Credits reset each calendar month.
- Credit reservation: a context reserves credits before an AI call, then consumes them when the call succeeds or releases them when it fails, so failed calls cost nothing. A reservation is refused when the pool is empty.
- Contract: the account's tier and limits (query); reserve, consume and release AI credits (commands).
- How the other contexts enforce limits, and why none is enforced before this context exists: [ADR-0008](adr/0008-enforce-limits-in-owning-context.md).

**Events**
- Published: `AiCreditsExhausted` (no consumer yet)
- Internal: `SubscriptionStarted` (Free, on `AccountRegistered`), `AiCreditsReserved`, `AiCreditsConsumed`, `AiCreditsReleased`
- *(stretch, with billing)* `SubscriptionUpgraded`, `SubscriptionDowngraded`, `SubscriptionCancelled`

**Consumes**: `AccountRegistered`, `AccountDeleted`

## Events

**Why a separate context:** the event is the shared parent of two independent things, the attendee list and the seating plans, and every context needs its owner and status.
It is separate from Attendees because the two change different state and are not always linked:
- an event exists without attendees, and editing the attendee list never changes the event;
- archiving, duplicating or deleting an event never changes an attendee by itself (duplication copies them only if the user chooses to);
- the attendee list has rules of its own (groups, seating rules, import, the attendee limit) and holds the attendees' personal data. The event holds no attendee data, but its name and location are confidential and may be personal data (people's names, a home address).

**Contents**
- `Event`: name, date (optional), location (optional), owner account, status (`Active`, `Archived`).
- Only the name is required to create an event; the owner adds the date and location once they know them. Every context must handle an event without a date or location.
- The date is one calendar day, with no time and no time zone. Past dates are allowed.
- Only the owner can see or change an event. For any other account it does not exist.
- Event names are unique per owner (trimmed, case-insensitive), across all of the owner's events, archived ones included; different owners may use the same name.
- Archived events are read-only everywhere and still count toward the event limit. Archiving cannot be undone; an archived event can still be duplicated or deleted.
- Deleting an event (active or archived) removes it for good and frees its place in the event limit; the other contexts delete their data for it.
- Deleting an account deletes all its events, one `EventDeleted` each.
- Duplication creates a new, active event that the user names (same name rules as a new event), with copy options, chosen by the user:
  - attendees;
  - groups and rules (only together with attendees, since they refer to them);
  - seating plans, with their tables but without seat assignments.
- Contract: whether an account may read or change an event (allowed, not found, read-only), so other contexts never apply the owner and archive rules themselves ([ADR-0007](adr/0007-event-access-verdict.md)).

**Events**
- Published: `EventDuplicated` (source event, new event, copy options), `EventDeleted`, `EventLimitReached` (no consumer yet)
- Internal: `EventCreated`, `EventDetailsUpdated`, `EventArchived`

**Consumes**: `AccountDeleted`

## Attendees

**Why a separate context:** one attendee list is shared by all seating plans of an event, and the groups and rules between attendees apply in every plan. Inside Seating Plans they would have to be repeated per plan.
Removing an attendee always removes their group memberships and rules: same state, always together, so they stay in this context.
`AttendeeRemoved` also unseats the attendee in Seating Plans, but that changes different state (seat assignments, which also change on their own), so it crosses the boundary as an integration event.

**Contents**
- `Attendee`: full name, notes (dietary and accessibility needs; information only, nothing reacts to them). Two attendees may have the same full name; an attendee is identified by id.
- Names and notes are personal data, and notes may be health data. They never appear in logs, error messages or integration events (which carry ids only), and removing an attendee or an event deletes them for good.
- `Group`: name, kind, members. An attendee can be in several groups (a couple inside a family).
  - `Couple`: exactly two members; **strict**: must sit in neighbouring seats.
  - `Family`, `Friends`, `Colleagues`: **preference**: same table, or nearby tables when the group doesn't fit, as close together as possible.
- `Rule` between two attendees, **strict**, applies in every plan of the event:
  - `NextTo`: neighbouring seats;
  - `SameTable`;
  - `Apart`: different tables.
- A rule always links exactly two different attendees; two attendees have at most one rule of each kind ("A `Apart` B" is the same rule as "B `Apart` A"). For more people, use a group (a preference) or several rules.
- Group members and both attendees of a rule belong to the same event as the group or rule.
- Strict constraints that contradict each other (for example a couple plus an `Apart` rule) are reported, not rejected. They are worked out from the current groups and rules whenever they are read, never stored.
- CSV import: all rows or none, counted against the attendee limit; each row raises `AttendeeAdded`. A row error gives the row number, never the row's content.
- Removing an attendee removes them from their groups (a couple left with one member is disbanded) and removes their rules, all at once. Each of those changes is published too (`AttendeeRemovedFromGroup`, `RuleRemoved`, `GroupDisbanded`), besides `AttendeeRemoved`.
- Contract: attendees, groups, rules and strict constraints of an event.

**Events**
- Published: `AttendeeRemoved`, `GroupCreated`, `AttendeeAddedToGroup`, `AttendeeRemovedFromGroup`, `GroupDisbanded`, `RuleAdded`, `RuleRemoved`, `AttendeeLimitReached` (no consumer yet)
- Internal: `AttendeeAdded`, `AttendeeDetailsUpdated`, `AttendeeListImported`, `ConflictingRulesDetected`

**Consumes**: `EventDuplicated` (copy attendees, groups and rules), `EventDeleted`

## Seating Plans

**Why a separate context:** it answers where everyone sits, which is the core of the product and works with or without AI.
Layout, seating, broken rules and share links are one context because they change the same state and always occur together:
- removing a table or seats always unseats whoever sat there (`TableRemoved`, `TableSeatsChanged` → `AttendeeUnseated`);
- every seat change always re-checks the strict constraints (`AttendeeSeated` → `SeatingRuleViolated` / `ViolationResolved`);
- a share link exists only for one plan, shows nothing but that plan, and always dies with it (`SeatingPlanDeleted` → `ShareLinkRevoked`).

**Contents**
- `SeatingPlan`: event, name, version, tables, seat assignments, broken-rule list, share links. An event has one or more plans (ceremony, reception); each plan has its own tables, all plans share the event's attendees. The version changes whenever the tables change.
- `Table`: number, name (auto-numbered, renameable), shape, position and rotation on a free canvas, seats.
  - Round: seat count, evenly spaced.
  - Rectangular: seat count per side.
  - Seats are numbered around the table.
- Seat assignment rules:
  - a seat holds at most one attendee; an attendee has at most one seat per plan;
  - dropped on a table: the first free seat is taken; a full table rejects the drop;
  - dropped on an occupied seat: the two attendees swap (if the dragged attendee had no seat, the displaced one becomes unseated);
  - removing seats or a table unseats whoever sat there.
- Neighbour: the seats on either side around a round table; on a rectangular table, neighbouring seats on the same side and around a corner, not the seat opposite.
- Broken rules: strict constraints (couples and rules) are checked against the assignments in every plan. Manual moves that break them are allowed without a warning; the plan shows a list of broken rules and a badge on the affected seats. Preferences (family, friends, colleagues) only guide the Seating Assistant.
- `ShareLink`: unguessable token, created date, revoked flag; no limit per plan. Anyone with the link sees the live plan, read-only: tables, seats and the names of seated attendees. Unseated attendees, notes, groups and rules are not shown.
- Contract: tables, seats, assignments and version of a plan.

**Events**
- Published: `SeatingPlanDeleted`, `SeatingLimitReached` (plans, tables or seats; no consumer yet)
- Internal:
  - Plans: `SeatingPlanCreated`, `SeatingPlanRenamed`, `SeatingPlanDuplicated`, `SeatingPlanCleared`
  - Layout: `TableAdded`, `TableMoved`, `TableRotated`, `TableRenamed`, `TableSeatsChanged`, `TableRemoved`
  - Seating: `AttendeeSeated`, `AttendeeMoved`, `AttendeesSwapped`, `AttendeeUnseated`
  - Checks: `SeatingRuleViolated`, `ViolationResolved`
  - Sharing: `ShareLinkCreated`, `ShareLinkRevoked`

**Consumes**: `EventDuplicated` (copy plans and tables), `EventDeleted`, `AttendeeRemoved`, group and rule events, `SuggestionAccepted`

## Seating Assistant

**Why a separate context:** a suggestion has a lifecycle of its own (requested, generated or failed, then accepted, rejected or discarded) and its own logic: a solver, and AI to turn free-text wishes into weights, paid with AI credits. Seating Plans works fully without it.
`SuggestionAccepted` is always followed by `SeatingPlanCleared` and `AttendeeSeated`, but those change the plan, not the suggestion, and they also happen without the Assistant. So the suggestion hands over its assignments in `SuggestionAccepted` and Seating Plans applies them.

**Contents**
- `SeatingSuggestion`: plan, status, plan version it was based on, seating wishes, interpreted wishes, whether AI was used, proposed assignments.
- MVP scope: generate a seating for the whole plan from scratch. Improving an existing seating is out of scope.
- One open suggestion per plan.
- Input: a snapshot taken when the suggestion is requested, of the attendees, groups and rules (Attendees) and the tables and seats (Seating Plans), plus optional **seating wishes** in free text (for example "keep the kids near their parents").
- Pipeline, deterministic code first and last:
  1. **Interpret wishes (AI, only when wishes are given):** credits are reserved in Subscriptions; the AI turns the wishes into weights between attendees or groups. The answer is validated (known attendees and groups, known weight kinds) and shown to the user with the suggestion. If the AI fails, the credits are released and the seating is built without the wishes, and the user is told so.
  2. **Solver (hand-written heuristic):** places strict constraints first (couples, then rules), then groups, then the rest; then improves the result by local search (swapping attendees) on a score where strict constraints outweigh preferences and interpreted wishes. Same input, same result. If there are more attendees than seats, the rest stay unseated.
  3. **Validate:** no seat used twice, every attendee known; the broken strict constraints are listed with the suggestion.
  4. *(stretch)* **Improve (AI):** the AI proposes swaps to the solver's result; the code keeps only swaps that break no strict constraint and raise the score.
- Without wishes, no AI is called and no credits are used.
- AI calls go through the shared Claude client; prompts and answer validation are this context's ACL.
- Accepting replaces the plan's current seating (the UI warns first). Before accepting, the suggestion is checked again: if the plan version has changed, a suggested attendee has been removed, or the event is archived, it is discarded instead.
- An open suggestion is also discarded when its plan or event is deleted.

**Events**
- Published: `SuggestionAccepted` (plan and assignments)
- Internal: `SeatingSuggestionRequested`, `SeatingWishesInterpreted`, `SeatingWishesInterpretationFailed`, `SeatingSuggestionGenerated` (records whether AI was used), `SeatingSuggestionFailed`, `SuggestionRejected`, `SeatingSuggestionDiscarded`

**Consumes**: `SeatingPlanDeleted`, `EventDeleted`

---

## Glossary of terms that cross contexts

- **Attendee**: a person at one event (a guest, a delegate, a pupil). Never "guest" in code.
- **Seating plan** (or **plan**): one arrangement of tables and seats for an event. A subscription level is a **tier**, never a "plan".
- **Strict constraint**: a couple or a rule; breaking one shows as a broken rule.
- **Preference**: a family, friends or colleagues group; guides the Seating Assistant only, never shows as a broken rule.
- **AI credit**: the unit every AI feature is paid with, from one monthly pool per account.