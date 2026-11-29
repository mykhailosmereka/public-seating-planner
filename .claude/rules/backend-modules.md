---
paths:
  - "src/SeatingPlanner.Modules.*/**"
  - "src/SeatingPlanner.Server/**"
  - "src/SeatingPlanner.MigrationService/**"
---
# Backend module conventions (reference: `Modules.Events`)
- `{Name}Module.cs` is the module's **only public type**: `Add{Name}Module(IHostApplicationBuilder)` + `Map{Name}Endpoints(IEndpointRouteBuilder)` (a `MapGroup("/{name}")` with `WithTags`). Everything else is `internal sealed`.
- Register a module (and add the project reference) in every host that uses what the module provides. Endpoints go in the Server. An `IModuleDatabaseInitializer` (its own schema) goes in the MigrationService. Message handlers go in the worker that processes them. When you add a host, list it in the Layout section of `AGENTS.md` with what it hosts. Why: a host only needs the module's services for the work it actually does. Extra registrations add configuration requirements, and a missing one breaks quietly.
- `Domain/` — entities with private ctors, `private set`, a static `Create(...)` factory that guards invariants, and `const` length limits reused by EF config. IDs are `Guid.CreateVersion7()`, `ValueGeneratedNever()`.
- `Features/{FeatureName}/{FeatureName}.cs` — one static class per slice: nested request/response records, a `Map{FeatureName}` extension (`WithName`, `WithSummary`), and an `internal` `HandleAsync` (so tests can call it) returning `TypedResults`. Inject the module's `DbContext` directly; reads use `AsNoTracking()` and project to the response record.
- `Persistence/` — `{Name}DbContext` with `public const string Schema` and `HasDefaultSchema(Schema)`, registered via `builder.AddModuleDbContext<T>(Schema)` (own schema + own migrations history table). `{Name}DatabaseInitializer` implements `IModuleDatabaseInitializer`; dev seeding must be idempotent and use fixed GUIDs.
- Add a migration after changing a module's entities or `DbContext`: `dotnet ef migrations add <Name> --project src/SeatingPlanner.Modules.<Module> --startup-project src/SeatingPlanner.MigrationService --context <Module>DbContext --output-dir Persistence/Migrations` (`--context` is required: the MigrationService hosts every module's DbContext). Migrations are applied by the MigrationService at startup, not by `dotnet ef database update`.
- Add a request for each new endpoint to `Server/SeatingPlanner.Server.http`.

## Module contracts ([ADR-0002](../../docs/adr/0002-module-contracts-projects.md))
- `SeatingPlanner.Modules.{Name}.Contracts` is the only thing other modules may use: public query interfaces, DTO records, enums and integration-event records. No EF Core, no ASP.NET Core, no package or framework references, no logic. Its only allowed project reference is `SeatingPlanner.Shared` (for `IntegrationEvent`).
- The module implements its contract interfaces as `internal sealed` classes and registers them in `Add{Name}Module`. A query interface returns DTOs, never entities or `IQueryable`.
- A module project references `Shared`, its own `*.Contracts` and other modules' `*.Contracts`, never another module project. Only hosts (Server, MigrationService) reference module projects. `tests/SeatingPlanner.Architecture.Tests` fails the build otherwise.
- A new module gets both projects at once: the module references its Contracts, both go in `src/SeatingPlanner.slnx` under `/Modules/`, and both get a `<ProjectReference>` in `tests/SeatingPlanner.Architecture.Tests` (a test fails until they do).

## Integration events ([ADR-0003](../../docs/adr/0003-in-process-integration-events.md))
- The event is a `sealed record` in the publisher's `*.Contracts`, named in the past tense (`EventDeleted`), deriving from `SeatingPlanner.Shared.IntegrationEvents.IntegrationEvent` (sets `EventId` UUIDv7 and `OccurredOn` UTC). It carries ids and values, never entities.
- Publish with `IEventPublisher.PublishAsync` only after the slice's own `SaveChangesAsync` has succeeded, never before or inside the transaction.
- A handler is an `internal sealed` `IIntegrationEventHandler<TEvent>` in the consuming module (`IntegrationEvents/{EventName}Handler.cs`), registered in `Add{Name}Module` with `builder.Services.AddIntegrationEventHandler<TEvent, THandler>()`.
- Handlers are idempotent: handling the same event twice gives the same result as once (delete if it exists, upsert, or check by a unique key). The outbox will deliver at least once.
- Each handler runs in its own DI scope. A failing handler is logged and traced, not retried, and does not stop the others.
- Only the Server calls `AddIntegrationEvents()`; the MigrationService never runs handlers. Inside one module, related changes happen in one transaction, not through events.

## Current account ([ADR-0005](../../docs/adr/0005-jwt-bearer-auth-current-account.md))
- Inject `SeatingPlanner.Shared.Identity.ICurrentAccount` to get the caller's `AccountId`. Never read claims, `HttpContext.User` or tokens in a module.
- In Development every request runs as `DevelopmentAccount.Id`; dev seed data that needs an owner uses that id. The dev scheme is registered only in Development (`Server/Authentication/ApiAuthentication.cs`).

## Data rules ([ADR-0004](../../docs/adr/0004-schema-per-module-ef-core.md))
- Every uniqueness rule gets a DB unique index in the module's EF config (plus the migration). Keep the handler's check for a friendly 400, and map a unique violation (`PostgresException` `23505`) from a race to the same 400 or a 409.
- Aggregates that users edit concurrently (first: `SeatingPlan`) use PostgreSQL `xmin` as the EF concurrency token (`uint Version` mapped with `.IsRowVersion()`). `DbUpdateConcurrencyException` returns 409 ProblemDetails.
