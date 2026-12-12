# Architecture

Short summary, loaded into every session. The full map (foundation decisions, module inventory,
conventions with examples, tech debt) is [`docs/architecture-map.md`](docs/architecture-map.md);
the domain design is [`docs/bc-map.md`](docs/bc-map.md); decisions are in [`docs/adr/`](docs/adr/).

## Style
- **Modular monolith** (ADR-0001): one ASP.NET Core Server hosts every bounded context as a module,
  orchestrated by .NET Aspire with PostgreSQL and a React SPA (pnpm workspace in `src/frontend`). A mobile app later uses the same `/api`.
- **Vertical slices** inside a module: one folder per feature (`Features/{Feature}/`), not per layer.
- **One module per bounded context** (Accounts, Subscriptions, Events, Attendees, Seating Plans,
  Seating Assistant). Each owns its schema; no cross-schema foreign keys (ADR-0004).

## Dependency rule
```
Server, MigrationService ──► Modules.{Name} ──► Modules.{Name}.Contracts
                                  │   └────────► Modules.{Other}.Contracts
                                  └────────────► Shared ◄── (Contracts may use Shared for IntegrationEvent)
```
- A module uses another module **only** through its `*.Contracts`: query interfaces + DTOs (calls)
  and integration-event records (events). Never its project, types or tables (ADR-0002).
- `*.Contracts`: plain interfaces, records, enums. No EF Core, ASP.NET Core, packages or logic.
- `Shared`: technical infrastructure only, never domain code.
- Hosts are composition roots: they register modules and map endpoints, nothing else.
- Frontend: `apps/web/src/features/{feature}` never imports another feature; `apps/web/src/pages/` composes them (ADR-0006).
- Checked by `tests/SeatingPlanner.Architecture.Tests` and ESLint (`dotnet cake --target=lint`).

## Where logic lives
| Logic | Place |
|---|---|
| Invariants of one entity | `Modules.{Name}/Domain/` — static `Create` factory, private setters |
| Use case (HTTP endpoint) | `Modules.{Name}/Features/{Feature}/{Feature}.cs` — `HandleAsync` |
| Persistence, migrations, dev seed | `Modules.{Name}/Persistence/` — own `DbContext` and schema |
| Answer another context needs | interface in `*.Contracts`, `internal` implementation in the module |
| Reaction to another context | `IIntegrationEventHandler<T>` in the consuming module (ADR-0003) |
| Caller's identity | `ICurrentAccount` from `Shared` (ADR-0005); Development signs in a fixed account |
| Event transport, DB helpers, AI client (later) | `SeatingPlanner.Shared` |
| Migrating every schema at startup | `SeatingPlanner.MigrationService` |
| Screens | `src/frontend/apps/web/src/features/{feature}/`, multi-context screens in `apps/web/src/pages/` |
| Reusable UI components, theme tokens | `src/frontend/packages/ui` (shadcn/ui) |

## Communication
- **Calls**: in-process, synchronous, mostly queries on the provider's contract.
- **Integration events**: published after `SaveChanges` into an in-memory `Channel`, delivered by a
  background dispatcher in the Server, one DI scope per handler. Handlers are idempotent; a PostgreSQL
  outbox replaces the channel later without changing them. Events in flight are lost on a crash (accepted).

## Data
- PostgreSQL, one schema + EF Core migrations per module, UUIDv7 ids, UTC `timestamptz`.
- Every uniqueness rule has a DB unique index; concurrently edited aggregates use `xmin` → 409.
- Errors are ProblemDetails; API changes are additive.

Conventions per area: `.claude/rules/backend-modules.md`, `backend-tests.md`, `frontend.md`;
per context: `events.md`, `attendees.md`.
