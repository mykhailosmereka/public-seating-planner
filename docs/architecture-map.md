---
status: current
mode: current   # current (brownfield scan) | greenfield-bootstrap (target foundation)
updated_at: "2026-11-30"
reflects_commit: "197079b"
---

# Architecture map — SeatingPlanner

> What the system **is** at `reflects_commit`, against the foundation fixed on 2026-11-29
> (§ Foundation decisions, `docs/adr/0001`–`0006`). The scaffold plan
> (`docs/features/_scaffold/tasks/tasks.json`, S1–S5) landed in `197079b`. Read by write-prd /
> architecture-design / design-data-model / implement-tasks. Refresh with `/sdlc:map-architecture`
> when the repo drifts past `reflects_commit`.
>
> **Product constraints:** MVP in about two months (no hard deadline); goals, non-goals and acceptance
> criteria in `SPEC.md`. A mobile app is planned after the MVP and must use the same HTTP API as the SPA.
>
> **Authoritative sources, not repeated here:** product idea → `README.md`; MVP scope → `SPEC.md`;
> bounded contexts, vocabulary, integration events → `docs/bc-map.md` (and one `README.md` per module
> folder); short architecture summary → `ARCHITECTURE.md`; stack, layout, commands, dependency and git
> rules → `AGENTS.md`; coding conventions → `.claude/rules/*.md`. Where they and this map disagree, they win.

## Stack

- Language / runtime: C# on .NET 10, SDK pinned `10.0.115` with `latestFeature` roll-forward (`global.json:6-7`); nullable + implicit usings in every project.
- Orchestration: .NET Aspire 13.6.5 (`src/SeatingPlanner.AppHost/SeatingPlanner.AppHost.csproj:1`, `Aspire.Hosting.PostgreSQL` / `Aspire.Hosting.JavaScript` 13.6.5 at `:18-19`).
- Backend: ASP.NET Core minimal APIs + `Microsoft.AspNetCore.OpenApi` 10.0.12; EF Core 10 via `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5 (`Server.csproj:10-11`); OpenTelemetry 1.17 through `SeatingPlanner.ServiceDefaults`.
- Database: PostgreSQL 18.3 (Aspire container; tests pin the same image by digest, `tests/SeatingPlanner.Testing/PostgresFixture.cs:27`).
- Frontend: pnpm 11 workspace + Turborepo 2 (`src/frontend/package.json`, `pnpm-workspace.yaml`, `turbo.json`); `apps/web`: React 19.3, TypeScript 6.0, Vite 8, Tailwind CSS 4; `packages/ui`: shadcn/ui (style `base-nova` on `@base-ui/react`), `lucide-react`; Node `>=20.19`. No router yet.
- Build quality: analyzers `AnalysisLevel` + `EnforceCodeStyleInBuild`, XML docs, lock files mandatory (`Directory.Build.props:7-11`); ESLint 10 + typescript-eslint 8 (one `eslint.config.js` per workspace package); Prettier 3 + `prettier-plugin-tailwindcss`.
- Tests: xUnit v3 4.0 on Microsoft.Testing.Platform (`global.json:3`), Shouldly 4.3, Testcontainers.PostgreSql 4.17; frontend Vitest 5 + React Testing Library + jsdom (`apps/web`).
- Build tooling: Cake 7.0 local tool (`.config/dotnet-tools.json`, `build.cake`) with targets `dev`, `test` (default), `lint`; CI in GitHub Actions (`.github/workflows/ci.yml`). Commands: `AGENTS.md` § Commands; sandbox variants: `.claude/rules/claude-code-sandbox.md`. License check: `node tools/check-licenses.mjs`.
- Not in code yet: AWS, Amazon Cognito, a JWT bearer package, the Anthropic Claude API client.

## Foundation decisions (2026-11-29)

| # | Decision | Record | Status in code at `197079b` |
|---|---|---|---|
| 1 | One modular monolith: .NET 10 + Aspire, React SPA, PostgreSQL; mobile is one more API client | ADR-0001 | exists |
| 2 | Each module exposes only `SeatingPlanner.Modules.{Name}.Contracts`; module → other module's `*.Contracts` only; architecture test | ADR-0002 | exists: projects for Events and Attendees (empty), test in `tests/SeatingPlanner.Architecture.Tests` |
| 3 | Integration events: `IIntegrationEvent` / `IIntegrationEventHandler<T>` / `IEventPublisher` in `Shared`, `Channel<T>` + background dispatcher, publish after `SaveChanges`, idempotent handlers; outbox later | ADR-0003 | transport exists and is hosted in the Server; no module publishes or handles an event yet |
| 4 | Schema per module, EF Core migrations, UUIDv7, UTC `timestamptz`, no cross-schema FKs; uniqueness → DB unique index; concurrent aggregates → `xmin` → 409 | ADR-0004 | exists, except unique indexes / `xmin` (none yet) |
| 5 | JWT bearer auth (Cognito later) behind `ICurrentAccount`; Development-only scheme with a fixed `AccountId` until Accounts lands; share links are the only anonymous endpoints | ADR-0005 | `ICurrentAccount` + Development scheme exist; no JWT scheme, `/api` not yet `RequireAuthorization` |
| 6 | REST JSON under `/api`, ProblemDetails for every error, additive-only changes; versioning decided when mobile starts | this map | exists (no versioning) |
| 7 | CI: GitHub Actions on PRs — locked restore, build, test, `dotnet format --verify-no-changes`, license check; frontend `pnpm install --frozen-lockfile`/lint/format/test/build | this map | exists |
| 8 | Event name unique **per owner** (trimmed, case-insensitive), DB unique index on `(OwnerId, lower(Name))` once Event has an owner | ADR-0004 | pending (Event owner); global check without an index today |
| 9 | Frontend: features never import each other; route-level screens in `src/pages/` compose features | ADR-0006 | exists (ESLint) |
| — | Deferred to the first feature that needs it: Claude client package (license check), frontend server-cache library, design system (`/sdlc:design-system`) | — | — |

## C4 — target baseline

All six contexts of `docs/bc-map.md` as modules of one Server process.

```mermaid
C4Container
    title Target containers — SeatingPlanner MVP
    Person(planner, "Owner (host or event planner)", "Plans events, attendees and seating")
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

Containers at `197079b`. Accounts, Subscriptions, Seating Plans and Seating Assistant exist only as
README folders; Cognito and the Claude API are not integrated.

```mermaid
C4Container
    title Current containers — SeatingPlanner (197079b)
    Person(planner, "Owner (host or event planner)", "Creates events and views attendee lists")
    Container(apphost, "AppHost", ".NET Aspire", "Starts postgres, then migrations, then server, then webfrontend")
    Container(spa, "webfrontend", "React 19, Vite, shadcn/ui", "SPA (pnpm workspace src/frontend); no screens yet")
    Container(server, "Server", "ASP.NET Core minimal APIs", "Composition root: Events and Attendees modules under /api, integration-event dispatcher, Development auth scheme, serves the built SPA")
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

| Module (context) | Path | Layers | Wired at | Status at `197079b` |
|---|---|---|---|---|
| Events (supporting) | `src/SeatingPlanner.Modules.Events` (+ `.Contracts`) | `Domain/`, `Features/`, `Persistence/` | `Server/Program.cs:16,39`, `MigrationService/Program.cs:13` | `Event` has only `Id`, `Name` (`Domain/Event.cs:17-19`). Slices: `CreateEvent`, `GetEvent`, `GetEvents`. Contracts project empty. Missing from bc-map: date, location, owner, status, archive, duplicate, delete, limit, published events, queries. |
| Attendees (supporting) | `src/SeatingPlanner.Modules.Attendees` (+ `.Contracts`) | `Domain/`, `Features/`, `Persistence/` | `Server/Program.cs:17,40`, `MigrationService/Program.cs:14` | `Attendee` has `Id`, `EventId`, `FullName`, `CreatedOn` (`Domain/Attendee.cs:23-30`). Slice: `GetAttendees` (paged, sorted). Contracts project empty. Missing: notes, add/edit/remove, groups, rules, CSV import, limit, events, `EventDeleted`/`EventDuplicated` handlers. |
| Accounts (generic) | `src/SeatingPlanner.Modules.Accounts` | `README.md` only | — | Not started (Cognito ACL planned). |
| Subscriptions (generic) | `src/SeatingPlanner.Modules.Subscriptions` | `README.md` only | — | Not started. |
| Seating Plans (core) | `src/SeatingPlanner.Modules.SeatingPlans` | `README.md` only | — | Not started. |
| Seating Assistant (core) | `src/SeatingPlanner.Modules.SeatingAssistant` | `README.md` only | — | Not started. |
| Shared (cross-cutting) | `src/SeatingPlanner.Shared` | `Persistence/`, `IntegrationEvents/`, `Identity/` | referenced by every module | `AddModuleDbContext<T>(schema)` (`Persistence/ModuleDbContextExtensions.cs:28-52`), `IModuleDatabaseInitializer`; event transport (`IntegrationEvents/*`, see Conventions); `ICurrentAccount` (`Identity/ICurrentAccount.cs:7-11`). Never domain code. |
| ServiceDefaults | `src/SeatingPlanner.ServiceDefaults` | — | `Server/Program.cs:9` | Aspire defaults: OpenTelemetry, health checks, resilience, service discovery. |
| Server (host) | `src/SeatingPlanner.Server` | composition + `Authentication/` | `AppHost/AppHost.cs:15-19` | Auth (`:12`), events (`:13`), modules, ProblemDetails (`:20`), OpenAPI (dev), `/api` group (`:38`), SPA fallback (`:48`). |
| MigrationService (host) | `src/SeatingPlanner.MigrationService` | worker | `AppHost/AppHost.cs:11-13` | `Worker.cs:20-51`; exit code 1 on failure (`:47`) so the Server does not start. |

Test projects: `tests/SeatingPlanner.Modules.{Events,Attendees}.Tests`, `SeatingPlanner.Architecture.Tests`,
`SeatingPlanner.Shared.Tests`, `SeatingPlanner.Server.Tests`; shared helpers in `SeatingPlanner.Testing`.

## Conventions (cited — the rules a new feature must match)

Full rules: `.claude/rules/backend-modules.md`, `backend-tests.md`, `frontend.md`. Reference implementation: `Modules.Events`.

- **Module wiring:** `{Name}Module` is the only public type, with `Add{Name}Module` + `Map{Name}Endpoints` (a `MapGroup` with `WithTags`) — `src/SeatingPlanner.Modules.Events/EventsModule.cs:19-36`. Hosts register only what they need — `src/SeatingPlanner.MigrationService/Program.cs:13-14`. Each module references its own `*.Contracts` and `Shared` — `SeatingPlanner.Modules.Events.csproj:18-19`.
- **Feature slice:** one static class per slice with nested request/response records, `Map{Feature}` (`WithName`, `WithSummary`) and an `internal HandleAsync` returning `TypedResults` — `src/SeatingPlanner.Modules.Events/Features/CreateEvent/CreateEvent.cs:12-63`.
- **Error handling:** validation → `TypedResults.ValidationProblem` keyed by field (`CreateEvent.cs:59-63`); not found → `TypedResults.Problem(404, …)` (`Features/GetEvent/GetEvent.cs:31-35`); unhandled → `AddProblemDetails` + `UseExceptionHandler` (`Server/Program.cs:20,28`). Domain factories guard invariants with `ArgumentException` (`Domain/Event.cs:23-29`); handlers validate first.
- **IDs:** `Guid.CreateVersion7()` in the factory, `ValueGeneratedNever()` in EF — `Domain/Event.cs:21`, `Persistence/EventsDbContext.cs:20`. Dev seeds use fixed v7-shaped GUIDs — `Persistence/EventsDatabaseInitializer.cs:12-16`.
- **Persistence:** one `DbContext` per module, `const Schema` + own `__EFMigrationsHistory`, registered with `AddModuleDbContext<T>` — `Persistence/EventsDbContext.cs:8`, `EventsModule.cs:21`. Handlers inject the `DbContext`; reads are `AsNoTracking()` + projection — `GetEvent.cs:25-29`. Cross-context references are plain ids, **no FK** — `Modules.Attendees/Persistence/AttendeesDbContext.cs:22-24`. Timestamps are UTC `DateTimeOffset` — `Modules.Attendees/Domain/Attendee.cs:46-49`.
- **Migrations:** EF Core code-first, `Persistence/Migrations/{yyyyMMddHHmmss}_{Name}.cs` per module, `dotnet ef migrations add … --context {Module}DbContext`, applied only by the MigrationService — e.g. `src/SeatingPlanner.Modules.Attendees/Persistence/Migrations/20261129085636_InitialCreate.cs`. Idempotent dev seed in `{Module}DatabaseInitializer` (`EventsDatabaseInitializer.cs:25-46`). Not SQL-first: `design-data-model` must produce EF entity/config changes + an EF migration, not `*.up.sql`.
- **Module contracts (ADR-0002):** `SeatingPlanner.Modules.{Name}.Contracts` — BCL only, no packages; empty for now. To put integration-event records there, add a `Shared` `ProjectReference` (allowed by ADR-0003; not present yet). Enforced by `tests/SeatingPlanner.Architecture.Tests/ModuleBoundaryTests.cs:50-120` (own contracts referenced, no other module project/assembly, contracts free of packages/EF/ASP.NET/Npgsql); modules discovered from `src/` (`Infrastructure/ModuleProjects.cs:20-25`) but every module and Contracts project must also be listed in `SeatingPlanner.Architecture.Tests.csproj:18-23` (checked at `ModuleBoundaryTests.cs:36`).
- **Integration events (ADR-0003):** records derive from `IntegrationEvent` (`EventId` v7, `OccurredOn` UTC — `Shared/IntegrationEvents/IIntegrationEvent.cs:7-22`); publish with `IEventPublisher.PublishAsync` after `SaveChanges` (`IEventPublisher.cs:4-11`); handle with `IIntegrationEventHandler<T>` (`IIntegrationEventHandler.cs:14-17`), registered via `AddIntegrationEventHandler<TEvent,THandler>()` (`IntegrationEventServiceCollectionExtensions.cs:24-32`). Transport: unbounded single-reader channel (`IntegrationEventChannel.cs:9-16`), dispatcher `BackgroundService` with one DI scope per handler (`IntegrationEventDispatcher.cs:62`), handler failures logged and skipped (`:69-74`), events with no handler dropped (`:45-49`), exact-type matching (`:23-24`). Registered by `AddIntegrationEvents()` in the Server only (`Server/Program.cs:13`). Tests: `tests/SeatingPlanner.Shared.Tests/IntegrationEvents/IntegrationEventDispatcherTests.cs`.
- **Caller identity (ADR-0005):** inject `ICurrentAccount.AccountId`; it throws when unauthenticated or the `account_id` claim is missing (`Shared/Identity/ClaimsCurrentAccount.cs:16,23-24`, `AccountClaimTypes.cs:7`). `AddApiAuthentication` registers the `Development` scheme (always signs in `DevelopmentAccount.Id` = `01a1ca7a-a000-7000-8000-000000000001`) only when `IsDevelopment` — `Server/Authentication/ApiAuthentication.cs:13-29`, `DevelopmentAuthenticationHandler.cs:18-24`, `Shared/Identity/DevelopmentAccount.cs:10`. Tests: `tests/SeatingPlanner.Server.Tests/Authentication/ApiAuthenticationTests.cs`.
- **Tests:** one project per module mirroring `Domain/`, `Features/`, `Persistence/`, `Infrastructure/`; slices tested through `HandleAsync`; real PostgreSQL per test via `PostgresFixture` and the module's `TestDatabase` (`tests/SeatingPlanner.Modules.Events.Tests/Infrastructure/TestDatabase.cs:14-27`); AAA comments, `{Method}_{Scenario}_{ExpectedResult}`, no mocking library — `tests/SeatingPlanner.Modules.Events.Tests/Features/CreateEventTests.cs:10`.
- **Build / CI:** `build.cake` — `test` (`:73-80`), `lint` (arch tests, `pnpm lint`, `pnpm format:check` (Prettier), `dotnet format` unless `--sandboxed`, license check — `:82-101`), `dev` (`:103-106`), `--msbuild-args` / `--sandboxed` (`:15-16`). CI (`.github/workflows/ci.yml`): backend job — `restore --locked-mode` (`:38`), build, `dotnet test`, format verify, license check (`:41-54`); frontend job — pnpm install, lint, Prettier check, test, build.
- **UI / styling:** shadcn/ui components in `packages/ui`, Tailwind CSS 4 utilities, theme tokens in `packages/ui/src/styles/globals.css` (detail below).

## Datastores

| Store | Engine | Accessed via | Notes |
|---|---|---|---|
| `seatingplannerdb` | PostgreSQL 18.3 (Aspire container, persistent volume, pgAdmin) — `AppHost/AppHost.cs:3-8` | EF Core + Npgsql, connection name `seatingplannerdb` (`Shared/Persistence/ModuleDbContextExtensions.cs`) | One schema per module: `events` (`events."Events"`), `attendees` (`attendees."Attendees"`, indexes `(EventId, CreatedOn, Id)` and `(EventId, FullName, Id)` — `AttendeesDbContext.cs:33-34`). No cross-schema FKs, no unique indexes, no `xmin` tokens yet. |

## Frontend / UI foundation

- **Workspace:** `src/frontend` — pnpm workspace (`apps/*`, `packages/*`), tasks run by Turborepo (`turbo.json`: `build`, `lint`, `test`, `typecheck`, `dev`); root scripts `pnpm test|lint|typecheck|build|format|format:check`. `supportedArchitectures` installs Linux and Windows native bindings together (`pnpm-workspace.yaml`).
- **App:** `apps/web` (package `web`, Aspire `webfrontend` via `AddViteApp(...).WithPnpm()`) — Vite + React, `@/` alias to `src`, `/api` proxied to the Server (`apps/web/vite.config.ts`), entry `src/main.tsx` → `ThemeProvider` → `App.tsx` (placeholder page, no screens yet).
- **Component library / design system:** `packages/ui` (`@workspace/ui`) — shadcn/ui, style `base-nova` on Base UI, base colour neutral, `lucide-react` icons (`components.json` in both packages). Components so far: `button`, `card`; `cn` helper in `src/lib/utils.ts`. No `docs/design/design-system.md` yet.
- **Design tokens:** CSS custom properties for light (`:root`) and dark (`.dark`) mapped to Tailwind colours via `@theme inline` in `packages/ui/src/styles/globals.css`. Fonts: `--font-sans` is Inter, `--font-mono` JetBrains Mono, `--font-serif` Source Serif 4, none of them bundled (system fallbacks); `@fontsource-variable/geist` is imported but not used by any token.
- **Theme:** `apps/web/src/components/theme-provider.tsx` — `light`/`dark`/`system`, stored in `localStorage` (`theme`), toggled with the `d` key; `useTheme()`.
- **State / data fetching:** none yet; the convention (typed `fetch` wrappers per feature in `api.ts`, `AbortController`, loading/error/empty states) is in `.claude/rules/frontend.md`.
- **Layers:** `features/{feature}/` imports only its own files (`no-restricted-imports` on `src/features/**`, also via `@/features`, `@/pages`, `@/App`, in `apps/web/eslint.config.js`); `pages/` composes features — ADR-0006.
- **Routing:** none yet (single page); the Server serves `index.html` for non-`/api` paths (`Server/Program.cs:48`).
- **Tests:** Vitest + React Testing Library + jsdom in `apps/web` (`vite.config.ts` `test`, `src/test/setup.ts`); only `src/App.test.tsx` so far.

## Where things live / closest precedents

- A new **bounded-context module** → turn its README folder into `src/SeatingPlanner.Modules.{Name}` + `.Contracts`, modelled on `Modules.Attendees`; register it in the Server and MigrationService; add `tests/SeatingPlanner.Modules.{Name}.Tests`; list the projects in `src/SeatingPlanner.slnx` **and** in `SeatingPlanner.Architecture.Tests.csproj`.
- A new **command slice** → `Modules.{Name}/Features/{Feature}/{Feature}.cs`, modelled on `CreateEvent` (`CreateEvent.cs:12`), tests like `CreateEventTests.cs`.
- A new **query slice** → single item like `GetEvent` (`GetEvent.cs:15-35`); paged/sorted list like `GetAttendees` (`Modules.Attendees/Features/GetAttendees/GetAttendees.cs:46-106`).
- A new **entity** → `Domain/` like `Attendee` (`Domain/Attendee.cs`), EF config in the module `DbContext`, then an EF migration.
- A **query another context needs** → interface + DTOs in the provider's `*.Contracts`, `internal` implementation in the provider (ADR-0002). No precedent yet — the first one sets it.
- An **integration event** → record in the publisher's `*.Contracts` (add the `Shared` reference), published after `SaveChanges`; idempotent handler in each consumer, registered with `AddIntegrationEventHandler` (ADR-0003). Only test precedents: `tests/SeatingPlanner.Shared.Tests/IntegrationEvents/TestEvents.cs`.
- The **caller's account** → inject `ICurrentAccount`; seed owned data with `DevelopmentAccount.Id`. No module precedent yet.
- A new **screen** → component in `src/frontend/apps/web/src/features/{feature}/` (one context) or page in `src/frontend/apps/web/src/pages/` (several), route in `App.tsx`; reusable UI via `pnpm dlx shadcn@latest add <name> -c apps/web` into `packages/ui`.
- A new **HTTP request sample** → `src/SeatingPlanner.Server/SeatingPlanner.Server.http`.
- The **Claude client** → no precedent; the first AI feature adds it to `Shared` per `docs/bc-map.md` § AI features.

## Constraints & known tech-debt

- **Contracts are empty and do not reference `Shared`** — the first cross-module query or event fills them; no module may reference another module's project (architecture test).
- **No events in use.** Transport exists, nothing publishes or handles. In-memory channel loses events in flight on a crash and failed handlers are not retried (accepted; outbox later, ADR-0003).
- **Auth only in Development.** No JWT/Cognito scheme, so outside Development there is no authentication; endpoints are anonymous (`EventsModule.cs:29`, `AttendeesModule.cs:27`) and `/api` has no `RequireAuthorization`. Requiring auth comes with owners (Events) / Accounts. The dev scheme must never be registered outside Development.
- **Event model is a stub** vs bc-map (no date, location, owner, status, archive). `CreateEvent` checks name uniqueness globally with no index (`CreateEvent.cs:38-50`), against ADR-0004; fix when Event gets an owner (decision 8).
- **Orphaned attendees.** No FK and no `EventDeleted` handler yet (the comment at `AttendeesDbContext.cs:23` anticipates one); `GetAttendees` returns an empty page for an unknown event.
- **Events migration history** contains `AddAttendees` + `RemoveAttendees` from before the split; data was not moved (dev seed re-creates it).
- **AI rules (bc-map § AI features):** shared Claude client in `Shared`, per-context ACL, deterministic fallback, credit reservation via Subscriptions; tests use hand-written fakes, never the real API.
- **Dependency licensing:** permissive only; traps in `AGENTS.md` § Dependencies; `node tools/check-licenses.mjs` after any package change; pin container images by digest.
- **Environment:** WSL + Claude Code sandbox: `dotnet build -m:1`, tests via `tools/run-tests-sandboxed.sh`, Linux node via nvm, `dotnet format` run by the user (`.claude/rules/claude-code-sandbox.md`).

## Reconciliation with the authored architecture docs

Authored sources: `ARCHITECTURE.md` (new in `197079b`, the short summary that points here), `SPEC.md`
(MVP scope), `AGENTS.md`, `.claude/rules/*.md`, `docs/bc-map.md`, the module README folders and
`docs/adr/0001`–`0006`. None was overwritten. The code matches them: modular monolith, vertical slices,
schema per module, Server as composition root, MigrationService gating startup, contracts projects with
an enforced boundary, in-process event transport, `ICurrentAccount`. Gaps, all expected for an early slice
rather than drift: `ARCHITECTURE.md` § Data states "every uniqueness rule has a DB unique index" and
"`xmin` → 409" — neither is in code yet (event-name check, decision 8); ADR-0005's JWT bearer scheme is
not wired yet; `ARCHITECTURE.md` lets Contracts use `Shared`, but no Contracts project references it yet.
Two of six contexts exist, both partially; the other four are README folders.
