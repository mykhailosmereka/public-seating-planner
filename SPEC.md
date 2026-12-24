# SeatingPlanner — specification of the first version (MVP)

Sources: [`README.md`](README.md) (product idea) and [`docs/bc-map.md`](docs/bc-map.md) (bounded contexts,
rules, events). Where this file and `docs/bc-map.md` disagree, `docs/bc-map.md` wins. Architecture:
[`ARCHITECTURE.md`](ARCHITECTURE.md), [`docs/architecture-map.md`](docs/architecture-map.md), [`docs/adr/`](docs/adr/).
Items marked *(stretch)* go into the MVP only if time allows. Target: about two months, no hard deadline.

## Problem
Hosts and professional event planners decide who sits where at weddings, dinners, galas and conferences
with spreadsheets and paper sketches. Changes (an attendee drops out, a couple must sit together) break
the plan, and nobody sees which seating rules are broken.

## Goals
1. An account creates an **event** (and so becomes its **owner**), builds its **attendee list** (by hand or
   CSV import) and records who belongs together (**groups**) and strict **rules** between attendees (next to,
   same table, apart).
2. The owner lays out **tables and seats** on a free canvas in one or more **seating plans** per event and
   seats attendees by drag and drop.
3. The app shows every **broken rule** in a plan at once and keeps plans consistent when attendees are
   removed or tables change.
4. The **Seating Assistant** proposes a full seating; optional free-text **seating wishes** are interpreted
   by AI and paid with **AI credits**. Without AI it still works deterministically.
5. A plan can be shared read-only through an unguessable **share link**.
6. Every account starts on the **Free tier** with fixed limits; the same HTTP API serves the SPA now and a
   mobile app later.

## Non-goals (first version)
- Paid tiers, billing and payment providers *(stretch: upgrade/downgrade)*.
- Workspaces, team members and invitations *(stretch)*.
- Improving an existing seating with the assistant (only "generate from scratch"); AI swap suggestions *(stretch)*.
- Acting on attendees' notes (dietary or accessibility needs are information only).
- A native mobile app (planned after the MVP); offline mode; real-time co-editing.
- Microservices, a message broker, or a third-party bus; the outbox is planned but not required for the MVP.

## Key decisions
| Decision | Record |
|---|---|
| Modular monolith: .NET 10 + Aspire, React SPA, PostgreSQL; six modules = six bounded contexts | ADR-0001, `docs/bc-map.md` |
| Modules talk only through `*.Contracts` (queries) and integration events; architecture test enforces it | ADR-0002 |
| In-process integration events (`Channel` + background dispatcher), idempotent handlers, outbox later | ADR-0003 |
| Schema per module, EF Core migrations, UUIDv7, UTC; DB unique index for every uniqueness rule; `xmin` → 409 | ADR-0004 |
| JWT bearer (Amazon Cognito) behind `ICurrentAccount`; Development signs in a fixed account; share links are the only anonymous endpoints | ADR-0005 |
| Frontend features never import each other; pages compose them | ADR-0006 |
| AI is a capability inside a context: shared Claude client, per-context ACL, deterministic code decides, paid with credits, falls back without AI | `docs/bc-map.md` § AI features |
| Only permissive open-source licenses | `AGENTS.md` § Dependencies |

## Free tier limits
| Limit | Free |
|---|---|
| Events per account (archived included) | 1 |
| Attendees per event | 40 |
| Seating plans per event | 1 |
| Tables per plan / seats per table | 5 / 12 |
| AI credits per calendar month (interpreting wishes costs 1) | 3 |

## Acceptance criteria (first version)
**Accounts and tiers**
- AC-1 A visitor can sign up and sign in; a confirmed sign-up creates an account on the Free tier.
- AC-2 Every API endpoint except share links requires a signed-in account; each account sees only its own data.
- AC-3 Reaching any Free-tier limit rejects the action with a clear error and leaves existing data unchanged.

**Events**
- AC-4 An account can create an event with only a name and becomes its owner; the date and location are optional
  and can be added later. The owner can edit, archive and delete it. Names are unique per owner (trimmed, case-insensitive). Archived events are read-only
  everywhere and still count toward the limit.
- AC-5 Deleting an event removes its attendees, groups, rules, plans, share links and suggestions.
- AC-6 Duplicating an event creates a new event and copies, as chosen: attendees; groups and rules (only with
  attendees); seating plans with tables but without seat assignments.

**Attendees**
- AC-7 The owner can add, edit and remove attendees (full name, notes) and import a CSV: all rows or none, within the limit.
- AC-8 The owner can create groups (couple of exactly two; family, friends, colleagues) and strict rules
  (next to, same table, apart). Contradicting strict constraints are reported, not rejected.
- AC-9 Removing an attendee removes their memberships and rules, disbands a couple left with one member,
  and unseats them in every plan.

**Seating plans**
- AC-10 The owner can add round or rectangular tables, move, rotate, rename and resize them; seats are numbered
  around the table. Removing seats or a table unseats whoever sat there.
- AC-11 Dropping an attendee on a table takes the first free seat (a full table rejects it); dropping on an
  occupied seat swaps the two. A seat holds one attendee; an attendee has at most one seat per plan.
- AC-12 After every change the plan lists broken strict constraints and marks the affected seats; manual
  moves that break them are allowed.
- AC-13 The owner can create and revoke share links; a link shows the live plan read-only (tables, seats, seated
  names only) without signing in, and dies with its plan.

**Seating Assistant**
- AC-14 The owner can request a suggestion for a plan (one open suggestion per plan). Without wishes no AI is
  called and no credits are used; the same input gives the same result.
- AC-15 With wishes, one credit is reserved; it is consumed on success and released if the AI fails, in which
  case the suggestion is built without the wishes and the owner is told so. No credits left → no AI call.
- AC-16 Accepting replaces the plan's seating after a warning; if the plan changed, a suggested attendee was
  removed or the event was archived, the suggestion is discarded instead.

**Quality**
- AC-17 Every feature ships with tests; CI (build, tests, format, lint, license check) is green on every PR.
- AC-18 Errors are ProblemDetails; validation errors name the field.
