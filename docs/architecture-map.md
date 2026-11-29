---
status: current
mode: greenfield-bootstrap   # current (brownfield scan) | greenfield-bootstrap (target foundation)
updated_at: "2026-11-29"
reflects_commit: "849ad0b"
---

# Architecture map — SeatingPlanner

> The **foundation** of the project: the target baseline fixed in the foundation session of
> 2026-11-29 (see § Foundation decisions and `docs/adr/0001`–`0006`), plus what already exists at
> `reflects_commit`. Every section separates *exists* from *target*. The skeleton that closes the gap
> is planned in `docs/features/_scaffold/tasks/tasks.json`. Read by write-prd / architecture-design /
> generate-data-model / implement-tasks. Refresh with `/sdlc:map-architecture` when the repo drifts
> past `reflects_commit`.
>
> **Product constraints:** MVP in about two months (no hard deadline). A mobile app is planned
> after the MVP and must use the same HTTP API as the SPA.
>
> **Authoritative sources, not repeated here:** product idea → `README.md`; bounded contexts, their
> vocabulary, integration events and contracts → `docs/bc-map.md`; stack, layout, commands, dependency
> and git rules → `AGENTS.md`; coding conventions → `.claude/rules/*.md`. This map links to them and
> records how far the code has got. Where they and this map disagree, they win.

## Stack

- Language / runtime: C# on .NET 10, SDK pinned `10.0.115` with `latestFeature` roll-forward (`global.json:6`); nullable + implicit usings in every project.
- Orchestration: .NET Aspire 13.6.5 (`src/SeatingPlanner.AppHost/SeatingPlanner.AppHost.csproj`, `Aspire.AppHost.Sdk/13.6.5`).
- Backend: ASP.NET Core minimal APIs + `Microsoft.AspNetCore.OpenApi` 10.0.12; EF Core 10 via `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5; OpenTelemetry 1.17 through `SeatingPlanner.ServiceDefaults`.
- Database: PostgreSQL 18.3 (Aspire container; the tests pin the same image by digest, `tests/SeatingPlanner.Testing/PostgresFixture.cs:27`).
- Frontend: React 19.2, react-router 8, TypeScript 5.9, Vite 8 (`src/frontend/package.json`).
- Build quality: analyzers `latest-recommended` + `EnforceCodeStyleInBuild`, lock files mandatory (`Directory.Build.props:4-10`); ESLint 10 (`src/frontend/eslint.config.js`).
- Tests: xUnit v3 on Microsoft.Testing.Platform (`global.json:3`), Shouldly, Testcontainers.PostgreSql 4.17; frontend Vitest 5 + React Testing Library + jsdom (`src/frontend/vite.config.ts:17-20`).
- Build / test / lint commands: see `AGENTS.md` § Commands (sandbox variants in `.claude/rules/claude-code-sandbox.md`). License check: `node tools/check-licenses.mjs`.
- Not in code yet (planned per `AGENTS.md` / `docs/bc-map.md`): AWS, Amazon Cognito, Anthropic Claude API client, CI pipeline (no `.github/`; target: GitHub Actions, see § Foundation decisions).

## Foundation decisions (2026-11-29)

| # | Decision | Record | Status in code |
|---|---|---|---|
| 1 | One modular monolith: .NET 10 + Aspire, React SPA, PostgreSQL; mobile is one more API client | `docs/adr/0001-modular-monolith-dotnet-aspire-react-postgres.md` | exists |
| 2 | Each module exposes only `SeatingPlanner.Modules.{Name}.Contracts` (query interfaces, DTOs, integration-event records); module → other module's `*.Contracts` only; reflection-based architecture test | `docs/adr/0002-module-contracts-projects.md` | scaffold S1 |
| 3 | Integration events: hand-written `IIntegrationEvent` / `IIntegrationEventHandler<T>` / `IEventPublisher` in `Shared`, `Channel<T>` + `BackgroundService` dispatcher in the Server, publish after `SaveChanges`, idempotent handlers; outbox later | `docs/adr/0003-in-process-integration-events.md` | scaffold S2 |
| 4 | Schema per module, EF Core code-first migrations, UUIDv7, UTC `timestamptz`, no cross-schema FKs; **uniqueness rules get a DB unique index**; concurrently edited aggregates use `xmin` → 409 | `docs/adr/0004-schema-per-module-ef-core.md` | exists, except indexes / `xmin` |
| 5 | JWT bearer auth (Cognito later) behind `ICurrentAccount` in `Shared`; Development-only fake scheme with a fixed `AccountId` until Accounts lands; share links are the only anonymous endpoints | `docs/adr/0005-jwt-bearer-auth-current-account.md` | scaffold S3 |
| 6 | REST JSON under `/api`, ProblemDetails for every error, additive-only changes; API versioning decided when the mobile app starts | this map | exists (no versioning) |
| 7 | CI: GitHub Actions on PRs — locked restore, build, `dotnet test`, `dotnet format --verify-no-changes`, frontend `npm ci`/lint/test/build, license check | this map | scaffold S4 |
| 9 | Frontend: features never import each other (lint rule on `src/features/**`); route-level screens in `src/pages/` compose features | `docs/adr/0006-frontend-pages-compose-features.md` | exists |
| 8 | Event name unique **per owner** (trimmed, case-insensitive), DB unique index on `(OwnerId, lower(Name))` once Event has an owner; the current global check stays until then | ADR-0004 | pending (Event owner) |
| — | Deferred to the first feature that needs it: Claude client package (license check), frontend server-cache library, design system (`/sdlc:design-system`) | — | — |

## C4 — target baseline

All six contexts of `docs/bc-map.md` as modules of one Server process. Accounts, Subscriptions,
Seating Plans and Seating Assistant, Cognito and the Claude API do not exist yet.

```mermaid
C4Container
    title Target containers — SeatingPlanner MVP
    Person(planner, "Host / event planner", "Plans events, attendees and seating")
    Person(viewer, "Share-link viewer", "Sees one plan read-only, anonymous")
    System_Ext(cognito, "Amazon Cognito", "Sign-up, sign-in, issues JWTs")
    System_Ext(claude, "Anthropic Claude API", "Interprets seating wishes")
    Container(spa, "webfrontend", "React, Vite", "SPA; a mobile app later uses the same API")
    Container(server, "Server", "ASP.NET Core", "Modules Accounts, Subscriptions, Events, Attendees, Seating Plans, Seating Assistant under /api; event dispatcher")
    Container(migrations, "MigrationService", ".NET worker", "Migrates every module schema, then exits")
    ContainerDb(db, "seatingplannerdb", "PostgreSQL 18", "One schema per module; outbox later")
    Rel(planner, spa, "Uses", "HTTPS")
    Rel(viewer, spa, "Opens share link", "HTTPS")
    Rel(planner, cognito, "Signs in", "Hosted UI, PKCE")
    Rel(spa, server, "Calls /api", "JSON, JWT bearer")
    Rel(server, cognito, "Validates tokens", "JWKS")
    Rel(server, claude, "AI calls via the Shared client", "HTTPS")
    Rel(server, db, "Reads and writes", "EF Core")
    Rel(migrations, db, "Migrates", "EF Core")
```

## C4 — system as it is

Only the containers that exist at `849ad0b`. The Accounts, Subscriptions, Seating Plans and Seating
Assistant modules, Cognito and the Claude API are not in code yet.

```mermaid
C4Container
    title Current containers — SeatingPlanner (849ad0b)
    Person(planner, "Host / event planner", "Creates events and views attendee lists")
    Container(apphost, "AppHost", ".NET Aspire", "Starts postgres, then migrations, then server, then webfrontend")
    Container(spa, "webfrontend", "React 19, Vite", "SPA: events list + create, attendees page")
    Container(server, "Server", "ASP.NET Core minimal APIs", "Composition root; hosts the Events and Attendees modules under /api; serves the built SPA")
    Container(migrations, "MigrationService", ".NET worker", "Runs every module's IModuleDatabaseInitializer (migrate, dev seed), then exits")
    ContainerDb(db, "seatingplannerdb", "PostgreSQL 18", "One schema per module: events, attendees")
    Rel(planner, spa, "Uses", "HTTPS")
    Rel(spa, server, "Calls /api", "JSON over HTTP, Vite proxy in dev")
    Rel(server, db, "Reads and writes", "EF Core, Npgsql")
    Rel(migrations, db, "Migrates and seeds", "EF Core")
    Rel(apphost, server, "Orchestrates")
    Rel(apphost, migrations, "Orchestrates")
```

## Module inventory

Bounded contexts are defined in `docs/bc-map.md`; each becomes one `SeatingPlanner.Modules.{Name}`
project. Status is what the code does today.

| Module (context) | Path | Layers | Wired at | Status at `849ad0b` |
|---|---|---|---|---|
| Events (supporting) | `src/SeatingPlanner.Modules.Events` | `Domain/`, `Features/`, `Persistence/` | `Server/Program.cs:10,30`, `MigrationService/Program.cs:13` | `Event` has only `Id`, `Name` (`Domain/Event.cs:17-19`). Slices: `CreateEvent`, `GetEvent`, `GetEvents`. Missing from bc-map: date, venue, owner, status, archive, duplicate, delete, limit, published events, contract. |
| Attendees (supporting) | `src/SeatingPlanner.Modules.Attendees` | `Domain/`, `Features/`, `Persistence/` | `Server/Program.cs:11,31`, `MigrationService/Program.cs:14` | `Attendee` has `Id`, `EventId`, `FullName`, `CreatedOn` (`Domain/Attendee.cs:23-30`). Slice: `GetAttendees` (paged, sorted). Missing: notes, add/edit/remove, groups, rules, CSV import, limit, events, contract, `EventDeleted`/`EventDuplicated` handlers. |
| Accounts (generic) | — | — | — | Not started (Cognito ACL planned). |
| Subscriptions (generic) | — | — | — | Not started. |
| Seating Plans (core) | — | — | — | Not started. |
| Seating Assistant (core) | — | — | — | Not started. |
| Shared (cross-cutting) | `src/SeatingPlanner.Shared` | `Persistence/` | referenced by every module | `AddModuleDbContext<T>(schema)` (`Persistence/ModuleDbContextExtensions.cs:28`), `IModuleDatabaseInitializer` (`Persistence/IModuleDatabaseInitializer.cs:8`). Target: the integration-event transport (ADR-0003), `ICurrentAccount` (ADR-0005), later the Claude client. Never domain code. |
| `*.Contracts` (target) | `src/SeatingPlanner.Modules.{Name}.Contracts` | public interfaces + records only | referenced by consuming modules | Not started; scaffold S1 creates them for Events and Attendees (ADR-0002). |
| ServiceDefaults | `src/SeatingPlanner.ServiceDefaults` | — | `Server/Program.cs:7` | Aspire defaults: OpenTelemetry, health checks, resilience, service discovery. |
| Server (host) | `src/SeatingPlanner.Server` | composition only | `AppHost/AppHost.cs:15` | Modules, ProblemDetails, OpenAPI (dev), `/api` group, SPA fallback (`Program.cs:39`). |
| MigrationService (host) | `src/SeatingPlanner.MigrationService` | worker | `AppHost/AppHost.cs:11` | `Worker.cs:20-51`; sets exit code 1 on failure so the Server does not start. |

## Conventions (cited — the rules a new feature must match)

The full rules are in `.claude/rules/backend-modules.md`, `backend-tests.md` and `frontend.md`; the
reference implementation is `Modules.Events`. One example of each:

- **Module wiring / registration:** `{Name}Module` is the only public type, with `Add{Name}Module` + `Map{Name}Endpoints` (a `MapGroup` with `WithTags`) — `src/SeatingPlanner.Modules.Events/EventsModule.cs:17-36`. Hosts register only the modules they need — `src/SeatingPlanner.MigrationService/Program.cs:12-14`.
- **Feature slice:** one static class per slice with nested request/response records, `Map{Feature}` (`WithName`, `WithSummary`) and an `internal HandleAsync` returning `TypedResults` — `src/SeatingPlanner.Modules.Events/Features/CreateEvent/CreateEvent.cs:13-57`.
- **Error handling:** validation errors → `TypedResults.ValidationProblem` keyed by field (`CreateEvent.cs:59-63`); not found → `TypedResults.Problem(404, title, detail)` (`Features/GetEvent/GetEvent.cs:31-36`); unhandled → `AddProblemDetails` + `UseExceptionHandler` (`Server/Program.cs:14,22`). Domain factories guard invariants with `ArgumentException` (`Domain/Event.cs:25-26`); handlers validate first so factories never throw on user input.
- **IDs:** `Guid.CreateVersion7()` in the factory, `ValueGeneratedNever()` in EF — `Domain/Event.cs:21`, `Persistence/EventsDbContext.cs:20`. Dev seeds use fixed v7-shaped GUIDs — `Persistence/EventsDatabaseInitializer.cs:12`.
- **Persistence / DB access:** one `DbContext` per module, `const Schema` + `HasDefaultSchema`, registered with `AddModuleDbContext<T>` (own schema, own `__EFMigrationsHistory`) — `Persistence/EventsDbContext.cs:8,14`. Handlers inject the `DbContext` directly; reads are `AsNoTracking()` + projection — `GetEvent.cs:25-29`. Cross-context references are plain ids with **no foreign key** — `Modules.Attendees/Persistence/AttendeesDbContext.cs:22-24`. Timestamps are UTC `DateTimeOffset` (`timestamptz`) — `Modules.Attendees/Domain/Attendee.cs:45-49`.
- **Migrations:** EF Core code-first, one migrations folder per module (`Persistence/Migrations/{yyyyMMddHHmmss}_{Name}.cs`), created with `dotnet ef migrations add … --context {Module}DbContext` and applied only by the MigrationService — e.g. `src/SeatingPlanner.Modules.Attendees/Persistence/Migrations/20261129085636_InitialCreate.cs`. Idempotent dev seeding in `{Module}DatabaseInitializer` — `Modules.Attendees/Persistence/AttendeesDatabaseInitializer.cs:57-78`. Not SQL-first: `generate-data-model` must produce EF entity/config changes + an EF migration, not hand-written `*.up.sql`.
- **Tests:** one test project per module mirroring `Domain/`, `Features/`, `Persistence/`, `Infrastructure/`; slices tested through `HandleAsync`; a real PostgreSQL per test via the shared `PostgresFixture` (`tests/SeatingPlanner.Testing/PostgresFixture.cs:22`) and the module's `TestDatabase` (`tests/SeatingPlanner.Modules.Events.Tests/Infrastructure/TestDatabase.cs:14`); AAA comments, `{Method}_{Scenario}_{ExpectedResult}` names, no mocking library. Example — `tests/SeatingPlanner.Modules.Events.Tests/Features/CreateEventTests.cs:15`.
- **Inter-module communication:** none in code yet. Target: query interfaces in the provider's `*.Contracts` project (ADR-0002) and integration events through the `Shared` transport (ADR-0003), as described in `docs/bc-map.md` § How the contexts talk. Today the only cross-module coupling is by id: `Attendee.EventId` (`Modules.Attendees/Domain/Attendee.cs:25`), and `GetAttendees` does not check that the event exists (`Features/GetAttendees/GetAttendees.cs:16-19`).
- **UI / styling:** vanilla CSS, global tokens/classes in `App.css`/`index.css`, co-located component CSS — `src/frontend/src/App.css:2-44` (detail below).

## Datastores

| Store | Engine | Accessed via | Notes |
|---|---|---|---|
| `seatingplannerdb` | PostgreSQL 18.3 (Aspire container, persistent volume, pgAdmin) — `AppHost/AppHost.cs:3-8` | EF Core + Npgsql, connection name `seatingplannerdb` (`Shared/Persistence/ModuleDbContextExtensions.cs:16`) | One database, one schema per module: `events` (`events."Events"`), `attendees` (`attendees."Attendees"`, indexes on `(EventId, CreatedOn, Id)` and `(EventId, FullName, Id)`). No cross-schema FKs. |

## Frontend / UI foundation

- **Component library / design system:** none (no third-party UI kit; no `shared/ui` folder). Shared look comes from global CSS classes. No `docs/design/design-system.md` yet.
- **Design tokens:** CSS custom properties in `:root`, dark by default with a `prefers-color-scheme: light` override — `src/frontend/src/App.css:2-44` (`--card-bg`, `--item-bg`, `--text-primary/secondary/tertiary`, `--accent-gradient-*`, `--error-*`, `--skeleton-bg-*`, `--cta-height`, `--focus-color`); base styles and reduced-motion in `src/frontend/src/index.css`.
- **Styling approach:** plain CSS files, one per component (`features/attendees/AttendeesList.css`), class names prefixed by feature (`attendees-*`, `events-*`).
- **Shared primitives (CSS classes):** `card`, `section-header`, `section-title`, `refresh-button` (the button style), `error-message`, `loading-skeleton` + `skeleton-row`, `visually-hidden`, `app-*` layout — `src/frontend/src/App.css:54-213`.
- **State / data-fetching:** no store or server-cache library; `useState` + `useEffect` with `AbortController`, typed `fetch` wrappers per feature in `api.ts` with typed errors (`NotFoundError`, `ValidationError`) — `src/frontend/src/features/events/api.ts:12-82`. Shareable view state in the URL (`useSearchParams`) — `src/frontend/src/features/attendees/AttendeesList.tsx:34-37`.
- **Layers:** `features/{feature}/` (one per backend context, imports only its own files — enforced by `no-restricted-imports` in `src/frontend/eslint.config.js`) and `pages/` (route-level screens that compose features, e.g. `EventDetailsPage`) — ADR-0006.
- **Routing:** `react-router` `BrowserRouter`, routes composed in `src/frontend/src/App.tsx` (`/` → `EventsList`, `/events/:eventId` → `EventDetailsPage`); the Server serves `index.html` for non-`/api` paths (`src/SeatingPlanner.Server/Program.cs:39`).
- **Closest UI precedent:** a page composing features → `EventDetailsPage` (loads the event, not-found state, hosts feature sections) — `src/frontend/src/pages/EventDetailsPage.tsx`; a list section → `AttendeesList` (loading/error/empty states, sortable table, pager, URL state) — `src/frontend/src/features/attendees/AttendeesList.tsx`; a form → `CreateEventForm` (`src/frontend/src/features/events/CreateEventForm.tsx:23`); tests → `AttendeesList.test.tsx`, `EventDetailsPage.test.tsx`, `EventsList.test.tsx`.

## Where things live / closest precedents

- A new **bounded-context module** (Accounts, Subscriptions, Seating Plans, Seating Assistant) → `src/SeatingPlanner.Modules.{Name}`, modelled on `Modules.Attendees` (the most recent one, split out in `849ad0b`); register it in the Server and MigrationService, add `tests/SeatingPlanner.Modules.{Name}.Tests`, list both in `src/SeatingPlanner.slnx`.
- A new **command slice** (create/update) → `Modules.{Name}/Features/{Feature}/{Feature}.cs`, modelled on `CreateEvent` (`src/SeatingPlanner.Modules.Events/Features/CreateEvent/CreateEvent.cs:13`), tests like `tests/SeatingPlanner.Modules.Events.Tests/Features/CreateEventTests.cs`.
- A new **query slice** → single item like `GetEvent` (`Features/GetEvent/GetEvent.cs:11`); paged/sorted list like `GetAttendees` (`Modules.Attendees/Features/GetAttendees/GetAttendees.cs:20`).
- A new **entity** → `Domain/` like `Attendee` (`Modules.Attendees/Domain/Attendee.cs:7`), EF config in the module `DbContext`, then an EF migration.
- A new **screen** → a component in `src/frontend/src/features/{feature}/` when it uses one context (modelled on `AttendeesList.tsx`), or a page in `src/frontend/src/pages/` when it combines contexts (modelled on `EventDetailsPage.tsx`, ADR-0006); add the route in `App.tsx`. A new section of the event details page → a feature component taking `eventId`, mounted in `EventDetailsPage`.
- A new **HTTP request sample** → `src/SeatingPlanner.Server/SeatingPlanner.Server.http`.
- A **query another context needs** → an interface + DTOs in the provider's `*.Contracts`, implemented internally in the provider (ADR-0002). Precedent after scaffold S1.
- An **integration event** → a record in the publisher's `*.Contracts`, published after `SaveChanges`; an idempotent handler in each consuming module (ADR-0003). Precedent after scaffold S2.
- The **caller's account** → inject `ICurrentAccount` (ADR-0005). Precedent after scaffold S3.
- The **Claude client** → no precedent; the first AI feature (Seating Assistant) adds it to `Shared` per `docs/bc-map.md` § AI features.

## Constraints & known tech-debt

- **No integration-event transport and no module contracts in code yet** — decided in ADR-0002 / ADR-0003, built by scaffold S1–S2. Until then no module may reference another module's project.
- **Known risk (accepted):** events still in the in-memory channel are lost if the process stops; no retry for a failed handler in the MVP. Fixed by the planned outbox (ADR-0003).
- **No authentication / no owner yet** — decided in ADR-0005. Scaffold S3 adds `ICurrentAccount` + the Development-only scheme; owners and limits come with the Events/Accounts features. The dev scheme must never be registered outside Development.
- **Event model is a stub** compared to bc-map (no date, venue, owner, status, archive). `CreateEvent` checks name uniqueness globally with no index (`CreateEvent.cs:38-50`); target is unique per owner with a DB index (decision 8). Change it when Event gets an owner.
- **Orphaned attendees.** Attendees reference events by id with no FK and no `EventDeleted` handler yet; `GetAttendees` returns an empty page for an unknown event.
- **Events migration history** contains `AddAttendees` + `RemoveAttendees` (`Modules.Events/Persistence/Migrations/20261123180339_*`, `20261129085630_*`) from before the split; the data was not moved to the `attendees` schema (dev seed re-creates it).
- **AI rules (bc-map § AI features):** shared Claude client in `Shared`, per-context ACL, deterministic fallback, credit reservation through Subscriptions; tests use hand-written fakes, never the real API (`.claude/rules/backend-tests.md`).
- **Dependency licensing:** only permissive licenses; known traps listed in `AGENTS.md` § Dependencies; run `node tools/check-licenses.mjs` after any package change; pin container images by digest.
- **Environment:** WSL + Claude Code sandbox: `dotnet build -m:1`, tests via `tools/run-tests-sandboxed.sh`, Linux node via nvm (`.claude/rules/claude-code-sandbox.md`). No CI pipeline yet.

## Reconciliation with the authored architecture doc

No `docs/architecture.md`. The authored sources are `AGENTS.md` (architecture, layout, stack),
`.claude/rules/*.md` (conventions), `docs/bc-map.md` (target domain design) and, since 2026-11-29,
`docs/adr/0001`–`0006` (foundation). The ADRs refine `docs/bc-map.md` (where contracts and the event
transport live, how auth works) without contradicting it. The rule that event names are unique per owner
(decision 8) was added to `docs/bc-map.md` § Events on 2026-11-29. The code matches
`AGENTS.md` and the rules: modular monolith, vertical slices, one schema per module, `Server` as
composition root, `MigrationService` gating startup. Against `docs/bc-map.md`, two of the six contexts
exist, both partially; no new contexts were introduced. The gaps are listed under Module inventory and
Constraints, and are expected — the code is an early slice, not drift.
