---
status: Accepted
owner: "Mykhailo Smereka"
reviewers: ["Tech Lead", "Security Lead"]
updated_at: "2026-12-13"
feature_size: M
stage: "04-05"
ticket: ""
target_surfaces: [backend-service, web-frontend]  # §4 — read (never re-derived) by design-api, complete-sequence-diagrams, break-tasks, plan-tests, review-feature
---

# Software Architecture Document — events

<!-- Stages 04-05 → see sdlc/plugin/skills/architecture-design/SKILL.md -->
<!-- 12 Arc42 sections. Empty sections — <!-- N/A: <one-line reason> -->. -->
<!-- C4 Context (L1) lives inline in §3. C4 Container (L2) lives inline in §5. -->
<!-- §6 Runtime view seeds the primary flow(s) here; complete-sequence-diagrams (stage 06) then -->
<!--    fills §6 with every critical flow / §5 AC — no cap. -->
<!-- Numbers in §10 come VERBATIM from PRD §6 NFR — no inventing, no rounding. -->

## 1. Introduction and goals

**Intent.** Turn the Events stub (id and name only) into a real, private parent for every other context. An **account** creates an event by giving only its name and becomes its **owner**; the date and location are added once known. The owner sees their event list and each **event hub**, edits and deletes events, and is told about the **event limit** before trying to go over it. Events answers the other contexts' "may this account see or change this event" question (project [ADR-0007](../../adr/0007-event-access-verdict.md)) and announces every deletion so they remove their data. Built inside the existing Events module and the existing SPA; no new deployable (PRD §1, §2; committed approach: Name-First, Fill-In-Later).

**Top-3 quality goals (1-liners; full scenarios in §10):**

1. **Privacy of owned events** — an event that isn't yours, or was deleted, looks exactly like one that never existed, in Events' own slices and in the verdict other contexts get.
2. **Integrity under concurrency** — 0 accounts over the event limit and 0 owners with two events of the same name, even when requests race.
3. **Delete completeness** — other contexts' data for a deleted event is gone within 1 min in ≥ 99.9% of deletes.

Latency, time to interactive and accessibility (PRD §6) are further scenarios in §10, not deciding goals.

**Stakeholders.**

| Role | Interest | Sign-off owner? |
|---|---|---|
| account | Creates an event by name and lands where it can act (US-01, US-06, US-07) | No |
| owner | Edits, lists, opens and deletes its events; nobody else sees them (US-02–US-05, US-08) | No |
| Attendees, Seating Plans, Seating Assistant contexts | Consume the access verdict and `EventDeleted`; remove their data for a deleted event (AC-15, AC-22) | No |
| Security Lead | New ownership boundary and first personal data in Events (PRD §6.1: review required) | Yes (security review) |
| Tech Lead | SAD approval | Yes |
| PM (Mykhailo Smereka) | PRD owner; §10 quality goals, §11 risk severities | No |

<!-- Decision overrides (¶4) — filled by the Step-7 critic resolution loop. -->

- **Decision override: stale saves of event details are refused (`xmin` → 409), against PRD AC-08 and the PRD §1 "Last save wins" bullet** — rationale (author): follow the repo convention of project ADR-0004; PRD AC-08 and the §1 bullet have since been rewritten to match.

## 2. Constraints

Source: [`docs/architecture-map.md`](../../architecture-map.md) § Stack (reflects `197079b`; backend code unchanged since, frontend workspace already reflected).

**Technical.**
- C# on .NET 10, SDK `10.0.115` (`global.json`); .NET Aspire 13.6.5 orchestration.
- ASP.NET Core minimal APIs; EF Core 10 via `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5; OpenTelemetry 1.17 through `ServiceDefaults`.
- PostgreSQL 18.3, one schema per module (`events` for this feature).
- SPA: React 19.3, TypeScript 6.0, Vite 8, Tailwind CSS 4 in the pnpm 11 + Turborepo 2 workspace `src/frontend`; components from `@workspace/ui` (shadcn/ui, style `base-nova` on Base UI, `lucide-react`). No router and no server-state library yet.
- Tests: xUnit v3 + Shouldly + Testcontainers.PostgreSql (real PostgreSQL); Vitest + React Testing Library + jsdom.
- Architecture: modular monolith with vertical slices (project ADR-0001, ADR-0002); in-process integration events (ADR-0003); schema per module, UUIDv7, DB unique index per uniqueness rule (ADR-0004); caller from `ICurrentAccount` (ADR-0005); frontend features never import each other (ADR-0006); access verdict for other contexts (ADR-0007); limits enforced in the owning context under an advisory lock (ADR-0008).

**Organisational.**
- One developer, inside the ~2-month MVP (`SPEC.md`); no hard deadline. Events goes first because Attendees, Seating Plans and the Seating Assistant build on an owned event (PRD §1).
- **Release:** Development only until Accounts brings JWT sign-in (ADR-0005). Outside Development there is no authentication scheme, so owners and privacy can't hold there; see §11.

**Conventions.**
- [`AGENTS.md`](../../../AGENTS.md), [`ARCHITECTURE.md`](../../../ARCHITECTURE.md), `.claude/rules/backend-modules.md`, `events.md`, `frontend.md`, `backend-tests.md`.
- Feature slices `Features/{Feature}/{Feature}.cs` with `internal HandleAsync` → `TypedResults`; errors as ProblemDetails; additive-only API changes under `/api`.
- Ids `Guid.CreateVersion7()`; UTC `timestamptz`; the event date is `DateOnly` (`date` column, no time zone).
- Dependencies: permissive licenses only (`AGENTS.md` § Dependencies), `node tools/check-licenses.mjs` after any package change, lock files committed.

**Regulatory / external.**
- Event name and location are **confidential** personal data: they may contain people's names and a home address (PRD §6.1). No specific regulation is named in the PRD.
- Security review required before release (PRD §6.1).
- Share links remain the only anonymous endpoints (ADR-0005); every Events endpoint requires a signed-in account.

## 3. Context and scope

SeatingPlanner lets an account plan seating for its occasions; the Events context holds the occasion itself: its owner, name, optional date and location, and the limit on how many an account may hold. This feature draws the trust boundary around the **owner**: only the account that created an event can reach it, through the SPA or through any other context, and every other context depends on Events' answer instead of applying the owner rule itself (project ADR-0007). Deleting an event crosses the boundary the other way: Events announces it and each context removes its own data.

**External systems (in / out):**

| Actor or system | Type | Interaction |
|---|---|---|
| account / owner | Person | Creates, lists, opens, edits and deletes its events in the SPA (one person; "owner" is the account in relation to an event it created) |
| Attendees context | System (internal, exists) | Will ask Events for the access verdict before reading or changing an event's attendee list; will consume `EventDeleted`. Neither is wired in this feature (PRD §6.1 known gap) |
| Seating Plans context | System (internal, planned) | Same verdict + `EventDeleted`; its share links stop showing a deleted event's plan (AC-15) |
| Seating Assistant context | System (internal, planned) | Same verdict + `EventDeleted` |
| Subscriptions context | System (internal, planned) | Will own the event limit; until it exists the limit is fixed at 1 inside Events (PRD §1 override, §4) |
| Amazon Cognito | System (external, planned) | Will sign the account in (JWT, ADR-0005); in Development a fixed account is signed in instead |

Trust boundary: the Server trusts only the account from `ICurrentAccount`; event ids, names and locations from the client are untrusted input (owner never taken from the request; name and location always rendered as plain text).

**C4 Context (L1):**

```mermaid
C4Context
    title Events feature — System Context

    Person(account, "Account (owner of its events)", "Creates an event by name, fills in date and location later, edits, lists and deletes its events")

    System(events, "SeatingPlanner — Events", "Owned events, event limit, access verdict for other contexts, deletion announcements")
    System(attendees, "Attendees context", "Attendee list per event; exists, not yet gated by the verdict")
    System(seating, "Seating Plans context", "Planned: seating plans and share links per event")
    System(assistant, "Seating Assistant context", "Planned: seating suggestions per event")
    System(subscriptions, "Subscriptions context", "Planned: owns tier limits; not used yet")
    System_Ext(cognito, "Amazon Cognito", "Planned sign-in and JWTs; Development signs in a fixed account")

    Rel(account, events, "Creates, views, edits, deletes events", "HTTPS, SPA")
    Rel(account, cognito, "Signs in (later)", "Hosted UI, PKCE")
    Rel(attendees, events, "Asks may this account see or change this event", "in-process contract")
    Rel(seating, events, "Asks the access verdict", "in-process contract")
    Rel(assistant, events, "Asks the access verdict", "in-process contract")
    Rel(events, attendees, "Announces EventDeleted", "integration event")
    Rel(events, seating, "Announces EventDeleted", "integration event")
    Rel(events, assistant, "Announces EventDeleted", "integration event")
    Rel(events, subscriptions, "Will read the event limit (later)", "in-process contract")
```

## 4. Solution strategy

**Target surface(s) (the first decision — what's being built):** `[backend-service, web-frontend]`

- `backend-service` — the Events module's API under `/api/events` in the existing Server, plus its in-process contract for other contexts (`SeatingPlanner.Modules.Events.Contracts`). A mobile app later uses the same API (project ADR-0001).
- `web-frontend` — screens in the existing SPA `webfrontend`, built from `@workspace/ui` (shadcn/ui, `base-nova`) components and the theme tokens in `packages/ui/src/styles/globals.css`; new primitives are added with `pnpm dlx shadcn@latest add`, never hand-rolled.
- Inline (no ADR): both containers already exist and project ADR-0001 fixed "monolith + React SPA, mobile reuses the API".

Feature ADRs live in `docs/features/events/adr/` and continue the project's numbering (0009+), so an ADR number is never ambiguous.

**Top strategic choices (the seeds for ADRs):**

1. **UI architecture: SPA routed with React Router, server data through TanStack Query** — the first multi-screen feature sets the pattern: routes `/` (landing), `/events`, `/events/new`, `/events/:eventId`; feature-owned query and mutation hooks over the `api.ts` wrappers; a mutation invalidates the list and hub queries so they show the latest details (AC-04, AC-05, AC-08, AC-13). The SPA itself is ADR-0001. → [ADR-0009](adr/0009-react-router-and-tanstack-query-in-the-spa.md)
2. **Event limit fixed at 1 inside Events, enforced under an advisory lock** — one internal `IEventLimit` returns 1; `CreateEvent` locks on the owner, counts and inserts in one transaction, so a double click or two tabs can't go over the limit (QG-2; AC-19, AC-20). The list response carries the limit and count for AC-18. Amends project ADR-0008 and closes PRD §8 OQ #2. → [ADR-0010](adr/0010-fixed-event-limit-in-events-under-advisory-lock.md)
3. **Ownership enforced in every query, one access verdict for other contexts** — every Events slice loads by id **and** owner (`ICurrentAccount`), so not-yours, deleted and never-existed are the same "not found" (QG-1; AC-21). Other contexts get the same check through `IEventAccess` in `Events.Contracts` (project ADR-0007, implemented in this feature for AC-22). No new ADR: ADR-0005 and ADR-0007 already decide it.
4. **Delete: hard delete, then `EventDeleted` over the in-memory channel; the outbox is a release gate** — Events deletes the row and publishes `EventDeleted(DeletedEventId)` after the commit (project ADR-0003). While nothing runs in production, losing an in-flight `EventDeleted` on a crash, or a failing handler that isn't retried, is accepted; the PostgreSQL outbox planned in ADR-0003 must exist before the first production release, because QG-3 (≥ 99.9% within 1 min) and AC-12's "deleted for good" depend on it (§11). No orphan-sweep query. Closes PRD §8 OQ #1. Inline: ADR-0003 already holds the decision; only the release gate is new.

Each tactical decision in later sections should be traceable to one of these strategic seeds. Tactical decisions that *contradict* a strategic choice are red flags — surface them in §11 Risks.

## 5. Building block view

**Style.** Vertical slices inside the modular monolith (project ADR-0001, ADR-0002): the **existing Events module is extended**, one folder per use case, each slice with its own request/response records and `internal HandleAsync`. Every slice filters by id **and** the owner from `ICurrentAccount`; the internal `IEventAccess` implementation reuses that same check, so Events has one owner rule (§4 choice 3). The SPA side follows ADR-0006 (features never import each other; pages compose them) and ADR-0009 (React Router, TanStack Query).

**Internal decomposition:**

```
src/SeatingPlanner.Modules.Events/
├── EventsModule.cs                 Add/Map; the /api/events group requires an authenticated caller
├── Domain/Event.cs                 + OwnerId, Date (DateOnly?), Location (string?), CreatedOn (UTC); name 3–100 after trim, location ≤ 200
├── Features/CreateEvent/           changed: owner from ICurrentAccount, limit lock + count (ADR-0010), name unique per owner
├── Features/GetEvents/             changed: owner filter, three-band order with the client's date, limit + count in the response
├── Features/GetEvent/              changed: owner filter (the hub's data)
├── Features/UpdateEventDetails/    new: replaces name, date and location together; version-checked, a stale save → 409 (xmin, §8)
├── Features/DeleteEvent/           new: hard delete, then EventDeleted
├── Access/EventAccess.cs           internal IEventAccess: same id + owner check as the slices
├── Limits/FixedEventLimit.cs       internal IEventLimit: returns 1 (ADR-0010)
└── Persistence/                    unique index (OwnerId, lower(Name)); migration; dev seed
src/SeatingPlanner.Modules.Events.Contracts/   (+ ProjectReference to SeatingPlanner.Shared)
├── IEventAccess.cs, EventAccessMode.cs (Read, Write), EventAccessResult.cs (Allowed, NotFound, ReadOnly)
└── IntegrationEvents/EventDeleted.cs, EventLimitReached.cs
src/frontend/apps/web/src/
├── features/events/                api.ts, query and mutation hooks, CreateEventForm, EventList,
│                                   EventDetailsForm, DeleteEventDialog (+ co-located tests)
├── pages/                          LandingPage, EventsPage, CreateEventPage, EventHubPage
│                                   (event details + coming-soon entries for attendees and seating plans)
├── App.tsx                         routes (ADR-0009)
└── main.tsx                        QueryClientProvider
```

**Shape decisions (inline):**
- **No `Status` column yet.** Archive is a non-goal (PRD §3); the archive feature adds the column and its migration.
- **`EventAccessResult.ReadOnly` is defined now** (project ADR-0007) but not returned until archive exists, so consumers map all three results from day one.
- **One update slice** replaces name, date and location together; clearing the date or location sends an empty value (AC-05). The request carries the version the client last read; a stale save is refused (§8).
- **Typed-name delete confirmation is UI-only.** The API's delete takes no name; the confirmation protects the owner from a misclick, ownership already protects the event. A future mobile client builds the same dialog.
- **Dev seed keeps its five events**, now owned by `DevelopmentAccount.Id` and given dates that cover every band of the list order (undated, upcoming, today, past), so the list can be tried in Development. The seed also adds one event owned by a second fixed account, which the Development sign-in never sees, so "not found" for another owner's event (AC-21) can be tried by opening its id. Consequence: the Development account starts over its own event limit, so create shows as unavailable there until seeded events are deleted; the seed re-adds missing seed rows on every start, bypassing the limit, so deleted seed events come back after a restart. The migration gives existing stub rows the Development account as owner (Development-only data).
- **List order** (AC-09): the server sorts in SQL using the calendar date the client sends with the list request (the SPA sends its local date), falling back to the server's UTC date when none is sent. A client's date only reorders its own events.
- **Limit up front** (AC-18): the list response carries the limit and the owner's current count; the landing page reads the same list to choose create or list (AC-16, AC-17).

**C4 Container (L2):**

```mermaid
C4Container
    title Events feature — Containers

    Person(account, "Account (owner of its events)", "Creates, lists, opens, edits and deletes its events")

    Container_Boundary(sp, "SeatingPlanner") {
        Container(spa, "webfrontend", "React 19, Vite, React Router, TanStack Query", "Events screens: landing, list, create, hub, edit, delete confirmation")
        Container(server, "Server: Events API", "ASP.NET Core minimal APIs", "Events module under /api/events, IEventAccess for other modules, integration-event dispatcher")
        Container(modules, "Other context modules", "ASP.NET Core, same Server process", "Attendees today, Seating Plans and Seating Assistant later: ask the verdict, handle EventDeleted")
        Container(migrations, "MigrationService", ".NET worker", "Applies the events schema migration, seeds Development data, exits")
        ContainerDb(db, "seatingplannerdb", "PostgreSQL 18", "Schema events: Events table, unique per owner name, advisory lock per owner")
    }

    Rel(account, spa, "Uses", "HTTPS")
    Rel(spa, server, "Calls /api/events", "JSON over HTTPS")
    Rel(server, db, "Reads and writes events, takes the limit lock", "EF Core, Npgsql")
    Rel(modules, server, "Asks may this account see or change this event", "in-process IEventAccess")
    Rel(server, modules, "Delivers EventDeleted", "in-memory channel")
    Rel(migrations, db, "Migrates and seeds", "EF Core")
```

## 6. Runtime view

<!-- Seeded by architecture-design; complete-sequence-diagrams (stage 06) adds a flow for every
     remaining critical flow / PRD §5 AC. Messages are semantic; endpoints and status codes arrive with design-api. -->

Participants are the §5 containers: `webfrontend`, `Server: Events API`, `seatingplannerdb`, `Other context modules`.

The `###` flows added by complete-sequence-diagrams use generic participants instead: `<user>` (the account or owner), `<ui>` (the SPA), `<service>` (the Events module, or a consuming context's module where labelled), `<data-store>`, `<client>` (another context's module) and `<message-bus>` (the in-memory integration-event channel). Every persist or read note is a hint for the data model's indexes.

**Critical flow 1: create an event within the limit (AC-01, AC-02, AC-03, AC-19, AC-20)**

```mermaid
sequenceDiagram
    actor Account
    participant Web as webfrontend
    participant Api as Server: Events API
    participant Db as seatingplannerdb
    Account->>Web: enters only the event name and submits
    Web->>Api: create event with the name
    Api->>Api: trim and check the name is 3 to 100 characters
    alt name invalid
        Api-->>Web: refused, name must be 3 to 100 characters
        Web-->>Account: message next to the name
    else name valid
        Api->>Db: begin transaction and take the advisory lock on the owner
        Api->>Db: count the owner's events and look for the same name ignoring case
        alt owner already at the event limit
            Api->>Db: roll back
            Api->>Api: publish EventLimitReached after the rollback
            Api-->>Web: refused, the Free tier allows 1 event
            Web-->>Account: event-limit message
        else same name already used by this owner
            Api->>Db: roll back
            Api-->>Web: refused, you already have an event with this name
            Web-->>Account: message next to the name
        else under the limit and name free
            Api->>Db: insert the event with the caller as owner, no date, no location
            Db-->>Api: committed, or a unique-name violation from a race
            Api-->>Web: created event id, or the same duplicate-name refusal
            Web-->>Account: opens the event hub
        end
    end
```

The second of two simultaneous creates waits on the advisory lock, then counts the first one's event and is refused with the event-limit message (AC-20).

### Edit event details

US-02, US-08: AC-02, AC-03 (rename), AC-04 to AC-08, AC-07b, AC-21 (change).

```mermaid
sequenceDiagram
    autonumber
    actor U as <user>
    participant UI as <ui>
    participant S as <service>
    participant D as <data-store>

    Note over U,UI: Precondition: the owner has the event hub open, with the details and the version it last read
    U->>UI: changes the name, date or location (an empty date or location clears it) and saves
    UI->>S: update details with name, date, location and the version last read
    S->>S: count the edit against the account's per-minute edit budget
    alt more than 10 edits by this account in the current minute
        S-->>UI: refused, too many edits
        UI-->>U: try again shortly, nothing saved
    else within the edit budget
        S->>S: trim and check the name is 3 to 100 characters and the location at most 200
        Note over S: a past date is accepted, the date is one calendar day with no time
        alt name or location invalid
            S-->>UI: refused, keyed to the name or the location
            UI-->>U: message next to the field, nothing saved
        else input valid
            S->>D: load the event where id and owner match, and look for another of the owner's events with the same name ignoring case
            D-->>S: the event or nothing, and any same-name event
            alt no event for this id and owner
                S-->>UI: not found, same as an event that never existed
                UI-->>U: event not found, nothing changed
            else another event of this owner has the same name
                S-->>UI: refused, you already have an event with this name
                UI-->>U: message next to the name, nothing saved
            else event found and name free
                S->>D: save name, date and location only if the row still has the version the client read
                Note over S,D: persists Event (name, date, location, new version), unique per owner and lower-cased name
                alt row version differs from the one the client read
                    D-->>S: version conflict, nothing saved
                    S-->>UI: refused as stale
                    UI->>S: reload the event
                    S-->>UI: the latest details and version
                    UI-->>U: event was changed elsewhere, shows the latest details
                else same name committed by a racing request
                    D-->>S: unique-name violation, nothing saved
                    S-->>UI: refused, you already have an event with this name
                    UI-->>U: message next to the name
                else saved
                    D-->>S: committed with a new version
                    S-->>UI: updated details and new version
                    UI->>UI: refresh the cached event list and hub
                    UI-->>U: hub and list show the new details, or Date not set and Location not set when cleared
                end
            end
        end
    end
    Note over U,UI: Postcondition: the details are saved and shown everywhere, or nothing is saved and the owner sees why
```

### View the event list

US-03, US-07: AC-09, AC-10, AC-18.

```mermaid
sequenceDiagram
    autonumber
    actor U as <user>
    participant UI as <ui>
    participant S as <service>
    participant D as <data-store>

    Note over U,UI: Precondition: the account is signed in
    U->>UI: opens the event list
    UI->>S: list my events with today's local calendar date
    Note over UI,S: without a client date the service uses its own UTC date
    S->>D: read the owner's events, undated first by name, then upcoming from the given date nearest first, then past most recent first, same date by name
    Note over S,D: reads Event by owner, sorted by date and name, today counts as upcoming (informs data-model indexes)
    D-->>S: the owner's events
    S->>S: add the event limit and the owner's current count
    S-->>UI: events with name, date and location, plus the limit and the count
    UI-->>U: each row shows its date and location, or Date not set and Location not set
    alt count has reached the limit
        UI-->>U: create shown as unavailable before anything is entered, the Free tier allows 1 event and deleting the existing event frees its place
    else under the limit
        UI-->>U: create is offered
    end
    Note over U,UI: Postcondition: nothing changed
```

### Open the event hub

US-04, US-08: AC-11, AC-21 (open by link).

```mermaid
sequenceDiagram
    autonumber
    actor U as <user>
    participant UI as <ui>
    participant S as <service>
    participant D as <data-store>

    Note over U,UI: Precondition: the account is signed in and has an event id, from its list or from a link
    U->>UI: opens an event from the list or by link
    UI->>S: get the event by id
    S->>D: read the event where id and owner match
    Note over S,D: reads Event by id and owner (informs data-model indexes)
    D-->>S: the event, or nothing
    alt no event for this id and owner (another owner's, deleted or never existed)
        S-->>UI: not found, the same answer in every case
        UI-->>U: event not found
    else the owner's event
        S-->>UI: name, date, location and version
        UI-->>U: hub shows the name, the date and location or Date not set and Location not set, and entry points for attendees and seating plans marked coming soon
    end
    Note over U,UI: Postcondition: nothing changed
```

**Critical flow 2: delete an event and announce it (AC-12, AC-13, AC-14, AC-15, AC-21)**

```mermaid
sequenceDiagram
    actor Owner
    participant Web as webfrontend
    participant Api as Server: Events API
    participant Db as seatingplannerdb
    participant Mods as Other context modules
    Owner->>Web: chooses delete on the event hub
    Web-->>Owner: confirmation names the event and what is lost, asks to type the name
    Owner->>Web: types the name and confirms
    Web->>Web: compare the typed name ignoring case and surrounding spaces
    alt typed name does not match
        Web-->>Owner: confirm stays disabled, nothing is sent
    else typed name matches
        Web->>Api: delete the event
        Api->>Db: delete the event where id and owner match
        alt no row for this id and owner
            Api-->>Web: not found, same as an event that never existed
            Web-->>Owner: event not found
        else row deleted and committed
            Api->>Api: publish EventDeleted with the event id after the commit
            Api-->>Web: deleted
            Web-->>Owner: back to the event list, the limit place is free
            Api-)Mods: deliver EventDeleted through the in-memory channel
            Mods->>Mods: each module removes its own data for the event
        end
    end
```

Until the outbox exists (§4 choice 4, §11), an `EventDeleted` still in the channel when the Server stops is lost, and a failing handler is logged, not retried.

### Land on create or the event list

US-06: AC-16, AC-17.

```mermaid
sequenceDiagram
    autonumber
    actor U as <user>
    participant UI as <ui>
    participant S as <service>
    participant D as <data-store>

    Note over U,UI: Precondition: the account is signed in
    U->>UI: opens the app
    UI->>S: list my events with today's local calendar date
    S->>D: read the owner's events
    Note over S,D: reads Event by owner (same read as View the event list)
    D-->>S: the owner's events
    S-->>UI: events plus the limit and the count
    alt the account owns no events
        UI-->>U: lands on create, where only the name is required
    else the account owns at least one event
        UI-->>U: lands on the event list, as in View the event list
    end
    Note over U,UI: Postcondition: nothing changed
```

### Access verdict for other contexts

US-08: AC-22. Service-level: another context's module asks, no UI.

```mermaid
sequenceDiagram
    autonumber
    participant C as <client>
    participant S as <service>
    participant D as <data-store>

    Note over C,S: Precondition: another context's module handles a request about an event for the signed-in account
    C->>S: may this account read or change this event (event id, account id, mode read or write)
    S->>D: read the event where id and owner match
    Note over S,D: same id and owner lookup as the slices (informs data-model indexes)
    D-->>S: the event, or nothing
    alt no event for this id and account (another owner's, deleted or never existed)
        S-->>C: NotFound
        C->>C: treats the event as not existing and changes nothing
    else the account owns the event
        S-->>C: Allowed, in both modes
        C->>C: goes on with its own read or change
    end
    Note over C,S: ReadOnly is defined for archived events but not returned until archive exists
    Note over C,S: Postcondition: nothing changed in the event
```

### Cross-cutting: deliver EventDeleted

US-05: the asynchronous side of AC-15 (the publish is in Critical flow 2).

```mermaid
sequenceDiagram
    autonumber
    participant P as <service> (publisher)
    participant B as <message-bus>
    participant H as <service> (consuming context)
    participant D as <data-store>

    Note over P,B: Trigger: an event was deleted and the transaction committed
    P->>B: publish EventDeleted with the event id only
    B->>H: deliver EventDeleted, one scope per handler
    H->>H: check idempotency with the event id as key, nothing left for it means nothing to do
    H->>D: delete this context's data for the event id
    Note over H,D: removes rows keyed by event id (informs data-model indexes on event id)
    D-->>H: deleted, or nothing to delete
    Note over H,B: no retry until the outbox exists, a failing handler is logged and traced
    alt handler fails
        H-->>B: fails with an error
        B->>B: log and trace the failure and drop the event (dead-letter arrives with the outbox)
    else server stops with the event still in the channel
        Note over P,B: the event is lost, accepted until the outbox release gate
    end
    Note over P,D: Postcondition: the consuming context holds no data for the deleted event, unless the event was lost or the handler failed
```

### Coverage: US/AC → flows

| ID | Realized by (§6 heading) | How | Note |
|---|---|---|---|
| US-01 | `Critical flow 1: create an event within the limit` | flow | |
| US-02 | `Edit event details` | flow | |
| US-03 | `View the event list` | flow | |
| US-04 | `Open the event hub` | flow | |
| US-05 | `Critical flow 2: delete an event and announce it`, `Cross-cutting: deliver EventDeleted` | flow | |
| US-06 | `Land on create or the event list` | flow | |
| US-07 | `View the event list`, `Critical flow 1: create an event within the limit` | flow | |
| US-08 | `Open the event hub`, `Edit event details`, `Critical flow 2: delete an event and announce it`, `Access verdict for other contexts` | flow | |
| AC-01 | `Critical flow 1: create an event within the limit` | flow | |
| AC-02 | `Critical flow 1: create an event within the limit`, `Edit event details` | branch | `alt name invalid` (create), `alt name or location invalid` (rename) |
| AC-03 | `Critical flow 1: create an event within the limit`, `Edit event details` | branch | `else same name already used by this owner` (create), `else another event of this owner has the same name` and `else same name committed by a racing request` (rename) |
| AC-03b | `Critical flow 1: create an event within the limit` | branch | `else under the limit and name free`: the name is looked up among the caller's own events only |
| AC-04 | `Edit event details` | branch | `else saved` |
| AC-05 | `Edit event details` | branch | `else saved`: an empty date clears it, list and hub show Date not set |
| AC-06 | `Edit event details` | flow | note on the validation step: a past date is accepted, one calendar day with no time |
| AC-07 | `Edit event details` | branch | `alt name or location invalid` |
| AC-07b | `Edit event details` | branch | `alt more than 10 edits by this account in the current minute` |
| AC-08 | `Edit event details` | branch | `alt row version differs from the one the client read` |
| AC-09 | `View the event list` | flow | |
| AC-10 | `View the event list` | flow | |
| AC-11 | `Open the event hub` | flow | |
| AC-12 | `Critical flow 2: delete an event and announce it` | flow | |
| AC-13 | `Critical flow 2: delete an event and announce it` | branch | `else row deleted and committed` |
| AC-14 | `Critical flow 2: delete an event and announce it` | branch | `alt typed name does not match` |
| AC-15 | `Critical flow 2: delete an event and announce it`, `Cross-cutting: deliver EventDeleted` | flow | Events' side only; each consuming context's handler ships with that context's feature (§11) |
| AC-16 | `Land on create or the event list` | branch | `alt the account owns no events` |
| AC-17 | `Land on create or the event list` | branch | `else the account owns at least one event` |
| AC-18 | `View the event list` | branch | `alt count has reached the limit` |
| AC-19 | `Critical flow 1: create an event within the limit` | branch | `alt owner already at the event limit` |
| AC-20 | `Critical flow 1: create an event within the limit` | branch | `alt owner already at the event limit`, reached by the second create after it waits on the advisory lock |
| AC-21 | `Open the event hub`, `Edit event details`, `Critical flow 2: delete an event and announce it` | branch | `alt no event for this id and owner` (open, change), `alt no row for this id and owner` (delete) |
| AC-22 | `Access verdict for other contexts` | flow | |

Coverage: 8/8 user stories · 24/24 ACs — 0 non-runtime N/A.

**Flags:**
- `Critical flow 1` and `Critical flow 2` are bold labels, not `###` headings, and use the concrete §5 container names. They were left untouched, so converting them to the generic `###` form is a manual edit.
- `Cross-cutting: deliver EventDeleted` has no retry and no dead-letter until the outbox exists. This is already decided (project ADR-0003, §4 choice 4, §11), so no new ADR is needed. The outbox release gate must add both.
- Index hints for design-data-model: Event by owner, sorted by date and name (list, landing, limit count); Event by id and owner (hub, edit, delete, verdict); unique owner + lower-cased name (create, rename); consuming contexts index their rows by event id.
- No participant outside §5: `<service> (consuming context)` and `<client>` are the §5 "Other context modules".

## 7. Deployment view

No new deployable. Everything runs under the Aspire AppHost, **in Development only** until Accounts brings sign-in (§2): PostgreSQL 18 container → `MigrationService` (events migration + Development seed, then exits) → **one `Server` process** (Events module under `/api/events`, integration-event dispatcher, the built SPA through `UseFileServer`) → the Vite dev server for `webfrontend` (proxies `/api` to the Server).

**Monitoring:**
- Latency: ASP.NET Core's built-in `http.server.request.duration` histogram, per route, through `ServiceDefaults` OpenTelemetry into the Aspire dashboard; p95 per operation is read from it (PRD §6 NFR).
- Events meter `SeatingPlanner.Events` (`System.Diagnostics.Metrics`, no package): counters `events.created`, `events.create_refused` (tag `reason` = `limit` | `name`), `events.deleted`, `events.edit_rate_limited`. Counters carry no event names or locations (§8).
- Tracing: existing ASP.NET Core and dispatcher spans; handler failures are already logged and traced by the dispatcher (ADR-0003).
- Alerts: none — Development has no alerting stack; alerting arrives with the first production deployment (AWS, not in code yet).

**Scaling thresholds:**
- Event list unpaged up to 50 events per owner (the PRD §6 latency bound; the Free tier allows 1). Paging is added when a tier allows more than 50.
- One Server instance. The advisory lock lives in PostgreSQL and holds across instances, but the in-memory integration-event channel and the edit rate limiter (§8) are per process: running more than one instance needs the outbox (ADR-0003) and a shared rate-limit store first (§11).

## 8. Crosscutting concepts

| Concept | Convention | Where defined |
|---|---|---|
| Authentication | Caller from `ICurrentAccount` only; the `/api/events` group requires an authenticated caller, so without a scheme (outside Development) it refuses instead of answering. The owner is never read from the request. | project ADR-0005, `.claude/rules/backend-modules.md` |
| Authorization | Every slice loads by id **and** owner; not yours, deleted and never existed all give the same 404 ProblemDetails. `IEventAccess` reuses that check (`NotFound` for another owner). | project ADR-0007, `.claude/rules/events.md` |
| Error handling | ProblemDetails: 400 validation keyed `name` / `location` (a `23505` unique violation from a race maps to the same 400 `name`); 404 not found; 409 event limit (ADR-0010); 409 stale save (Concurrency row); 429 too many edits (ADR-0011). | `.claude/rules/backend-modules.md`, here |
| ID strategy | `Guid.CreateVersion7()` in the factory, `ValueGeneratedNever()` | project ADR-0004 |
| Dates | `Date` is `DateOnly` (`date` column), no time and no time zone; past dates allowed. List order uses the calendar date the client sends (§5). | `docs/bc-map.md` § Events, §5 |
| Concurrency | `Event` uses PostgreSQL `xmin` as the EF concurrency token (`uint Version`, `.IsRowVersion()`). The update request carries the version the client last read (design-api picks the form); a stale save → 409 ProblemDetails, nothing saved, and the SPA shows "This event was changed elsewhere" and reloads the details. Matches PRD AC-08 (rewritten after this decision). Delete is not version-checked. | project ADR-0004 |
| Rate limiting | Edits (update details only): 10 per account per fixed 1-minute window, built-in ASP.NET Core limiter, policy `events-edit`, 429 "try again shortly". | [ADR-0011](adr/0011-rate-limit-event-edits-with-fixed-window-limiter.md) |
| Logging / privacy | Event name and location are never written to logs, traces, metric tags, ProblemDetails `detail` or integration events; only ids. | PRD §6.1, here |
| Output encoding | Name and location are always rendered as plain text by React; no `dangerouslySetInnerHTML`, no HTML in API responses. | PRD §6.1, here |
| Integration events | `EventDeleted(DeletedEventId)` after the delete commits (not `EventId`, which every integration event already has as its own id); `EventLimitReached(AccountId)` after a create refused for the limit; records in `Events.Contracts`, ids only. In-memory channel until the outbox (§4 choice 4). | project ADR-0003, `.claude/rules/backend-modules.md` |
| Internationalisation | N/A — English only in the MVP | — |
| Accessibility | Flows built from Base UI primitives in `@workspace/ui`; keyboard-only interaction tests plus an automated axe-core check (MPL-2.0, unmodified) in the Vitest component tests, run in CI; 0 critical violations. | PRD §6 NFR, here |
| Observability | OpenTelemetry via `ServiceDefaults`; `SeatingPlanner.Events` meter (§7) | §7 |

## 9. Architecture decisions

| # | Title | Status | Section |
|---|---|---|---|
| [0009](adr/0009-react-router-and-tanstack-query-in-the-spa.md) | Route the SPA with React Router and load server data with TanStack Query | Accepted | §4 |
| [0010](adr/0010-fixed-event-limit-in-events-under-advisory-lock.md) | Enforce a fixed event limit of 1 inside Events under an advisory lock until Subscriptions exists | Accepted | §4 |
| [0011](adr/0011-rate-limit-event-edits-with-fixed-window-limiter.md) | Rate-limit event edits per account with ASP.NET Core's built-in fixed-window limiter | Accepted | §8 |

ADR files live under `docs/features/events/adr/NNNN-<title>.md`; numbering continues the project sequence (`docs/adr/0001`–`0008`).

**Project ADRs this feature applies without a new record** (the decisions above are the only new ones; three ADRs is below the usual 5–12 for an M feature because the foundation ADRs already cover most of the design):

| Project ADR | Applied as | Section |
|---|---|---|
| [0001](../../adr/0001-modular-monolith-dotnet-aspire-react-postgres.md) | Target surfaces `[backend-service, web-frontend]`; SPA | §4 |
| [0003](../../adr/0003-in-process-integration-events.md) | `EventDeleted` over the in-memory channel; the outbox is a release gate before production | §4, §6 |
| [0004](../../adr/0004-schema-per-module-ef-core.md) | Unique index `(OwnerId, lower(Name))`; `xmin` on `Event` | §5, §8 |
| [0005](../../adr/0005-jwt-bearer-auth-current-account.md) | Owner from `ICurrentAccount`; Development-only release | §2, §8 |
| [0007](../../adr/0007-event-access-verdict.md) | `IEventAccess` implemented in this feature | §4, §5 |
| [0008](../../adr/0008-enforce-limits-in-owning-context.md) | Amended by ADR-0010 for events | §4 |

## 10. Quality requirements

QG-1 to QG-3 expand the §1 top-3 goals; QG-4 to QG-6 are the remaining PRD §6 targets. Quoted numbers are verbatim from PRD §6.

**QG-1. Privacy of owned events** (AC-21, AC-22; PRD §6.1)
- **When:** account B opens, changes or deletes an event owned by account A, or an event that was deleted; or another module asks `IEventAccess` about A's event for account B.
- **Then:** B gets the same 404 ProblemDetails (and the same `NotFound` verdict) as for an id that never existed, and nothing changes; A gets `Allowed`. Event names and locations never appear in logs, traces, metric tags, error details or integration events.
- **How verify:** per-slice integration tests on real PostgreSQL (`tests/SeatingPlanner.Modules.Events.Tests`, Testcontainers) asserting the not-yours and deleted responses equal the never-existed response; `IEventAccess` tests for every result in both modes; a capturing-logger test that a create, edit and delete write no name or location to log output.

**QG-2. Integrity under concurrency** (AC-03, AC-19, AC-20)
- **When:** an account with no events submits two creates at the same moment; or one owner saves the same name (differing in case or spaces) from two requests at once.
- **Then:** "0 accounts over the limit; 0 owners with two events of the same name" — exactly one create succeeds, the other is refused with the event-limit message; a bypassed name check ends in the unique index and the same 400 `name`.
- **How verify:** "automated concurrency test on every build": parallel `CreateEvent` calls on separate connections against real PostgreSQL, asserting one row and one 409; a test that forces the `23505` path and asserts 400 `name`. The "periodic count in production" starts with the first production release (§11).

**QG-3. Delete completeness** (AC-13, AC-15)
- **When:** the owner deletes an event that other contexts hold data for.
- **Then:** "other contexts' data for a deleted event gone within 1 min in ≥ 99.9% of deletes".
- **How verify:** in this feature, a test that `DeleteEvent` publishes `EventDeleted` exactly once, after the commit, and never on a 404; each consumer's handler and its idempotency are tested in that consumer's feature. The "periodic check for data whose event no longer exists" needs an Events contract query (which of these event ids no longer exist), added together with the outbox before the first production release (§4 choice 4, §11).

**QG-4. Server latency**
- **When:** an owner creates, edits or deletes an event; or opens the event list or hub as an owner with up to 50 events.
- **Then:** p95 "≤ 300 ms" for create / edit / delete; p95 "≤ 200 ms for an owner with up to 50 events" for list and hub.
- **How verify:** "server request-duration metric per operation": `http.server.request.duration` p95 per route in the Aspire dashboard, from a pre-release run against an owner seeded with 50 events.

**QG-5. Time to interactive, create screen**
- **When:** a new account opens the create screen for the first time.
- **Then:** interactive in "≤ 2 s on a mid-range phone over 4G".
- **How verify:** "lab run in CI or before release": a Lighthouse lab run (Apache-2.0, dev-only) with the mobile preset (throttled 4G and CPU) against the production build, before release.

**QG-6. Accessibility**
- **When:** the create, edit, delete and hub flows are used with a keyboard only, and their screens are scanned.
- **Then:** "fully keyboard-operable; 0 critical automated accessibility violations".
- **How verify:** "automated accessibility check in CI": keyboard-only user-event tests and an axe-core scan (MPL-2.0, unmodified) in the Vitest component tests of `features/events` and the event pages, run by the frontend CI job.

## 11. Risks and technical debt

| Risk / debt | Severity | Mitigation | Owner |
|---|---|---|---|
| No authentication outside Development: without the JWT scheme there are no real owners and no privacy (architecture map § Constraints) | High | Release to Development only (§2); the `/api/events` group requires an authenticated caller, so it refuses rather than answers when no scheme exists; JWT sign-in arrives with Accounts (project ADR-0005) | Mykhailo Smereka |
| Any account can read any event's attendee list: `GetAttendees` does not ask `IEventAccess` yet (PRD §6.1 known gap) | High | Accepted for this feature (PRD scoping); the Attendees feature adopts the verdict (AC-22); the Development-only release limits exposure | Mykhailo Smereka |
| `EventDeleted` lost when the Server stops with it in the channel, or when a handler fails (no retry) | Medium | Accepted while nothing runs in production (§4 choice 4); the PostgreSQL outbox (project ADR-0003) is a release gate before the first production deploy; the orphan-check contract query (accepted debt below) ships with it | Mykhailo Smereka |
| No `EventDeleted` handler in Attendees: deleting an event leaves its attendee rows (architecture map: orphaned attendees) | Medium | The Attendees feature adds an idempotent handler; AC-15 is met for attendees only then | Mykhailo Smereka |
| One Server instance assumed: the integration-event channel and the edit rate limiter live in process memory | Low | Outbox and a shared rate-limit store before running more than one instance (§7) | Mykhailo Smereka |
| PRD production measurements (periodic over-limit / duplicate-name count, periodic orphan check) cannot run before production | Low | Added with the first production release (§10 QG-2, QG-3) | Mykhailo Smereka |
| Brownfield: stub rows in `events."Events"` have no owner; the Events migration history carries `AddAttendees` + `RemoveAttendees` from before the split | Low | The new migration gives existing rows the Development account as owner (Development-only data); design-data-model reviews the EF-generated SQL | Mykhailo Smereka |
| The Development account is seeded over its own event limit (five events, §5) | Low | Documented in §5; delete seed events to try create; they return on the next start | Mykhailo Smereka |

**Accepted debt (acceptable in v1, plan to fix later):**
- The event limit is a hard-coded 1 inside Events; replace `FixedEventLimit` with a read from `Subscriptions.Contracts` when Subscriptions exists ([ADR-0010](adr/0010-fixed-event-limit-in-events-under-advisory-lock.md)).
- No way yet to run the PRD §6 "periodic check for data whose event no longer exists": other contexts cannot read the `events` schema (ADR-0004), so an Events contract query (which of these event ids no longer exist) is added together with the outbox before the first production release (§10 QG-3).
- Fixed-window edit limit allows a burst at a window boundary, and edits refused for validation still use a permit ([ADR-0011](adr/0011-rate-limit-event-edits-with-fixed-window-limiter.md)).
- No `Status` column until the archive feature; `EventAccessResult.ReadOnly` is defined but never returned until then.
- The typed-name delete confirmation exists only in the SPA; a mobile client must build the same dialog.
- The event list is unpaged; paging is added when a tier allows more than 50 events.
- Delete-to-reset (create, use, delete, repeat on the Free tier) is allowed by definition (PRD §6.1, glossary "event limit").

## 12. Glossary

Domain terms are canonical in [`CONTEXT.md`](CONTEXT.md) § Glossary (one-line summaries here; CONTEXT wins on any difference). Technical terms below are this SAD's.

| Term | Meaning |
|---|---|
| account | One signed-in person's identity, which owns its events and whose tier sets the event limit. Not an owner in general, not an attendee. |
| owner | The account that created an event and the only account that can see or change it; for any other account the event does not exist. |
| event | An occasion one account owns and plans seating for, with a name and, once known, one calendar date and a location. Not an integration event. |
| event hub | The owner's home screen for one event: name, date, location and entry points for attendees and seating plans (coming soon). Holds no data of its own. |
| event limit | The most events one account may own at the same time (1 on the Free tier); deleting an event frees its place. |
| delete | Removing an event for good with everything planned for it in other contexts; no undo. Not archive. |
| archive | (Not in this feature) moving an event to a final read-only state; still counts toward the limit. |
| access verdict | Events' answer to "may this account read or change this event": `Allowed`, `NotFound` or `ReadOnly` (`IEventAccess`, project ADR-0007). `NotFound` covers not-yours, deleted and never-existed alike. |
| integration event | A record that something happened, published by one module for others (`EventDeleted`, `EventLimitReached`); carries ids only. |
| advisory lock | A PostgreSQL lock on a number (here the owner's id hashed), held until the transaction ends; serialises one owner's creates (ADR-0010). |
| outbox | The planned table that stores integration events in the same transaction as the change, so none is lost (project ADR-0003); a release gate here. |
| `xmin` | PostgreSQL's row version, used by EF Core as the concurrency token; a save based on an older version is refused with 409 (§8). |
| fixed window | A rate-limit window that counts requests per whole minute and then resets (ADR-0011). |
| Development account | The fixed account (`DevelopmentAccount.Id`) that the Development-only scheme signs every request in as (project ADR-0005). |
