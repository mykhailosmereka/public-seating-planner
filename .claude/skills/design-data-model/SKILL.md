---
name: design-data-model
model: inherit
effort: medium
agents: [explorer]
description: >-
  Use to design the data model AND the EF Core change set that builds it in one
  pass — entities, EF configuration, indexes and the migration to add, not a vague
  plan. Greenfield-first: reads PRD §5 Acceptance criteria + sad.md §5 Building block view
  + the sequence diagrams, then writes docs/features/{slug}/data-model.md with the
  change set STAGED in its Migration plan section (nothing under src/ changes —
  implement-tasks applies it and runs dotnet ef migrations add when the feature is
  actually built) and an audit report. Brownfield delta via --mode brownfield;
  drift-only via --drift-only. Applies the repo's DB conventions (ADR-0004: EF Core
  code-first, schema per module, UUIDv7, CreatedOn-only audit, hard delete, a unique
  index per uniqueness rule, xmin for concurrent edits, no CHECK/trigger/DB
  default/cross-schema FK, "DB as dumb storage"). Hard-refuse if PRD.md or sad.md is
  missing. Triggers on
  "data model for {slug}", "schema for {slug}", "generate migrations for {slug}",
  "DB design + migration", "/design-data-model {slug}".
  Output: docs/features/{slug}/data-model.md (with the staged Migration plan).
triggers:
  - /design-data-model
  - "data model for"
  - "schema for"
  - "generate migrations for"
  - "DB design + migration"
stage: "07"
---

# Skill: design-data-model

End-to-end runner for the persistence cut: data model + EF Core change set + drift check in one pass. Greenfield-first by default (a new module or entity); brownfield delta as `--mode brownfield`. Output is **concrete** — the entity properties, the `OnModelCreating` configuration, the migration name and the `dotnet ef` command, not a plan — but **staged in the Migration plan section of `data-model.md`, never written under `src/`.** `implement-tasks` applies the staged change set to the module (`Domain/`, `Persistence/{Module}DbContext.cs`) and runs `dotnet ef migrations add`, which stamps the migration's timestamp, only when the feature is actually being built. This is deliberate: `design-data-model` is a design stage several steps before `implement-tasks`, so a half-designed model must not reach a build where the MigrationService (a teammate's `dotnet run`, CI, a deploy) applies it to a real database.

## Owner

Backend Lead.

## When to use

- "data model for <slug>", "schema for <slug>", "generate migrations for <slug>".
- After PRD + sad.md §5 Building block view + at least the critical sequences exist. Run after `complete-sequence-diagrams` so the skill knows every table the runtime needs.
- `/design-data-model <slug>` — explicit invocation.
- `/design-data-model <slug> --mode brownfield` — analyze the module's existing EF model (`Persistence/Migrations/{Module}DbContextModelSnapshot.cs`) and propose a delta.
- `/design-data-model <slug> --drift-only` — just compare the domain layer against the current schema; no generation.
- Skip if `data-model.md` exists AND every entity in it has an entry in its Migration plan.

## Inputs

- `<slug>` — same as for PRD / SAD.
- **Gate (hard refuse if missing):**
  - `docs/features/<slug>/PRD.md` — entities show up in §4 User stories and §5 Acceptance criteria.
  - `docs/features/<slug>/sad.md` — §5 Building block view says which module owns each entity and what changes. The SAD has no ER diagram; `data-model.md` draws the first one.
  - If either is missing: STOP, suggest `/create-prd <slug>` or `/sdlc:architecture-design <slug>`.
- Optional: the sequence diagrams in `sad.md §6` — each `persists <Entity> (…)` / `reads <Entity> by …` note is an index candidate (one index per query, justified).
- Optional: the domain layer (`src/SeatingPlanner.Modules.{Name}/Domain/*` + `Persistence/{Name}DbContext.cs`) — drift detection only.
- **Convention source:** `docs/architecture-map.md` (from `sdlc:map-architecture`) — read its Conventions (Persistence, Migrations) and Data stores sections to learn **which module and schema** own the data and **how a migration is added and applied**, instead of re-scanning from scratch. The defaults below restate the same conventions. For **drift detection** specifically, `explorer` still reads the **actual entities and EF configuration** (the map gives layout; drift needs the real property source). Re-scan only if the map is absent or stale.

## Defaults (applied, not detected)

These defaults are baked into the skill and into the baseline `.claude/rules/migrations.md` the skill writes on first run. They restate this repo's conventions ([ADR-0004](../../../docs/adr/0004-schema-per-module-ef-core.md), `.claude/rules/backend-modules.md`, `docs/architecture-map.md` § Conventions). When a module's existing code differs, the skill applies the defaults and flags the divergence in the audit report so the team can decide.

| Topic | Default | Why |
|---|---|---|
| Migration authoring | **EF Core code-first** — entity in `Domain/`, configuration in `{Module}DbContext.OnModelCreating`, migration generated by `dotnet ef migrations add`; never hand-written SQL migration files | The C# model is the contract; EF keeps the model snapshot and the migrations in step (ADR-0004). Review the generated SQL with `dotnet ef migrations script`. |
| Migration name | EF's `Persistence/Migrations/{yyyyMMddHHmmss}_{Name}.cs` (+ `.Designer.cs` and the updated `{Module}DbContextModelSnapshot.cs`); `{Name}` is a PascalCase verb phrase (`AddEventOwnerAndDetails`); one migration per module per change | EF stamps the timestamp at `migrations add`, so parallel branches don't collide on a number; a conflicting snapshot shows up at merge. |
| Applying | Only the MigrationService applies migrations, tracked in each module's own `__EFMigrationsHistory`; the dev seed in `{Module}DatabaseInitializer` is idempotent with fixed GUIDs | A migration runs once per database; re-running the seed is safe. |
| Audit columns | `CreatedOn` (`DateTimeOffset`, UTC, set by the domain factory, no DB default) only — **no `UpdatedOn`** | Immutable-first: `UpdatedOn` is opt-in per entity, only when the entity is genuinely mutable AND the PRD requires it. Otherwise changes go through an audit table or event log. |
| Delete strategy | Hard delete (+ audit table if business requires history); other contexts remove their own data when they handle the `{Entity}Deleted` integration event | No `DeletedOn`, no status column for delete, no cascade across schemas (ADR-0003, ADR-0004). |
| PK | `Guid Id` from `Guid.CreateVersion7()` in the domain factory, `ValueGeneratedNever()` | Time-ordered ids, no insert-sequence contention. |
| Naming | EF defaults in the module's schema: PascalCase plural table from the `DbSet` (`events."Events"`), PascalCase columns from the properties, `IX_{Table}_{Columns}` indexes | Matches the existing modules; no naming configuration to maintain. |
| Cross-context references | Another context's entity is a plain `Guid` property (`EventId`), never a FK or a navigation | Each module owns its schema (ADR-0004). |
| Uniqueness | Every uniqueness rule → a unique index (`HasIndex(...).IsUnique()`); the handler's check stays for a friendly 400, a `23505` from a race maps to the same 400 or a 409 | Rules must hold under concurrent requests (ADR-0004). |
| Concurrency | An aggregate edited concurrently gets `uint Version` mapped with `.IsRowVersion()` (PostgreSQL `xmin`); `DbUpdateConcurrencyException` → 409 ProblemDetails | A stale save is refused, not silently overwritten (ADR-0004). |
| Indexes | One per real query (from the sequences), declared with `HasIndex` | Each index has a write cost. On a large table that already holds data, consider Npgsql's `IsCreatedConcurrently()` to avoid long write locks. |
| Breaking changes | Auto-decompose to 3-step expand → backfill → contract, one EF migration per phase | Zero-downtime by default. |
| New required column on existing table | Auto-decompose: add nullable → backfill → make required | Default zero-downtime path. |
| String columns | `HasMaxLength(Entity.XMaxLength)` from a `const` on the entity that validation reuses → `character varying(N)`; unbounded `text` only for URLs / long descriptions | Schema-as-documentation; bounds drive validation. |
| Dates and times | Instants: UTC `DateTimeOffset` → `timestamp with time zone`; calendar days: `DateOnly` → `date` | Npgsql accepts only UTC values for `timestamptz`. |
| JSONB | Only for semantically opaque payload (settings, metadata), mapped with `HasColumnType("jsonb")` | Structured fields → first-class columns. |
| Forbidden | `HasCheckConstraint`, triggers, DB defaults (`HasDefaultValue`, `HasDefaultValueSql`), identity / sequence / HiLo keys, a FK or navigation into another module's schema | "DB as dumb storage" — business logic lives in code; the DB holds only PK / required / max length / unique index / same-schema FK / indexes. |
| Multi-DB (replica, sharding) | Out of scope | Single-DB only. |
| Partitioning, materialized views | Out of scope | Perf optimization, not contract. |

## Protocol

1. **Prereq check (hard) + branch.** `test -f docs/features/<slug>/PRD.md && test -f docs/features/<slug>/sad.md` → exit ≠ 0 = refuse with a pointer to which prereq is missing. Then, before writing anything, switch to this stage's own branch: `git switch -c feature/<slug>-data-model` (or `git switch` to it if it exists) — not the previous stage's branch, never `main` or `release/*`.

2. **Rules bootstrap (ask first).** If `.claude/rules/migrations.md` is absent in the repo root, show the user [`./templates/rules-migrations-baseline.md`](./templates/rules-migrations-baseline.md) and ask whether to add it as `.claude/rules/migrations.md` — it changes how Claude works on every module's `Domain/` and `Persistence/`, not just this feature. Write it only on a yes; on a no, go on without it and note that in the audit report.

3. **Read the architecture map for module and migration conventions (read-only).** Read `docs/architecture-map.md` (from `sdlc:map-architecture`) **first** — its Conventions (Persistence, Migrations) and Data stores sections tell you **which module and schema** own the data and **how a migration is added** (`dotnet ef migrations add … --context {Module}DbContext`, applied only by the MigrationService). This is an **apply-time hint** for `implement-tasks`, not a license to touch `src/` here. The map also gives module layout, saving a re-scan. If a module's existing code differs from the defaults above (e.g. it has `UpdatedOn`, or a uniqueness rule without a unique index), apply the defaults and **flag the divergence in the audit report** so the team can decide. Re-scan with `explorer` only if the map is absent or stale.

4. **Read prereqs in this order:**
   a. PRD §5 Acceptance criteria — extract entity candidates (and §4 User stories for context).
   b. sad.md §5 Building block view — which module owns each entity and what changes (e.g. `Domain/Event.cs + OwnerId, Date (DateOnly?), Location (string?)`). The SAD has no ER diagram; `data-model.md` draws the first one.
   c. `sad.md §6` sequences — each note like `Note over S,D: persists Event (name, date, location, new version)` or `reads Event by owner, sorted by date and name` becomes a query requirement → an index candidate.
   d. (Optional) the domain layer (`src/SeatingPlanner.Modules.{Name}/Domain/*` + `Persistence/{Name}DbContext.cs`) — if present, build a property-vs-column map for drift detection (the `explorer` agent reads the real source).
   e. (Brownfield only) the module's `Persistence/Migrations/{Module}DbContextModelSnapshot.cs` — read the current schema **offline** (no live DB connection).

5. **Aggregate roots.** Ask the user (or infer from PRD acceptance criteria): which aggregate roots own what? A Seating plan aggregates its Tables and Seats; an Attendee refers to its Event only by `EventId`, because the Event lives in another context (no FK). Without explicit aggregates the FK graph turns into a hairball.

6. **PK strategy.** `Guid.CreateVersion7()` app-side by default. Confirm with the user only if a PRD acceptance criterion demands a different PK (e.g. a lookup slug as PK).

7. **Properties + constraints** per entity, applying the defaults:
   - `HasMaxLength(N)` for bounded strings, with N a `const` on the entity taken from PRD validation (e.g. "name 3–100 characters" → `NameMaxLength = 100` → `character varying(100)`); unbounded `text` only for long descriptions / URLs.
   - Required vs optional from the PRD (nullable reference and value types for optional ones, e.g. `DateOnly? Date`).
   - `jsonb` only for opaque payloads (one-line justification in the `Notes` column).
   - `CreatedOn` (UTC `DateTimeOffset`, set by the factory). **No `UpdatedOn`** unless the entity is genuinely mutable AND the PRD requires it (surface this explicitly — never add `UpdatedOn` silently).
   - A unique index per uniqueness rule; a `uint Version` row version (`xmin`) on an aggregate edited concurrently.
   - **No `HasCheckConstraint`, no trigger, no DB default, no FK into another module's schema** — required / max length / unique index / same-schema FK only.
   - `<!-- TBD -->` where honestly undecided.

8. **Indexes per query.** Each sequence note that writes or reads an entity becomes one index candidate; discard candidates with no concrete query; print a "Query it serves" justification column. No "just in case" indexes.

9. **Write `docs/features/<slug>/data-model.md`** from [`./templates/data-model.md`](./templates/data-model.md):
   - ER Mermaid diagram (manual layout — a clean ordered block, not auto-generated).
   - One entity table per aggregate.
   - Indexes table with `Query it serves` filled.
   - Migration plan (step 10).
   **Validate the `erDiagram` per the `sdlc` plugin's `_shared/mermaid-check.md`** (`~/.claude/plugins/marketplaces/sdlc/plugin/skills/_shared/mermaid-check.md`) (render-parse with `mmdc` if available, else the structural lint — valid cardinality glyphs + `type name` attribute lines; fix before continuing — never commit a broken diagram).

10. **Stage the EF change set — in `data-model.md`, never under `src/`.** Fill the **Migration plan** section of `data-model.md`, one entry per module: the entity changes (new or changed properties with their types, new guards in the `Create` factory), the `OnModelCreating` configuration (`HasMaxLength`, `IsRequired`, `HasIndex(...).IsUnique()`, `IsRowVersion()`), the migration name with its `dotnet ef migrations add <Name> --project src/SeatingPlanner.Modules.<Module> --startup-project src/SeatingPlanner.MigrationService --context <Module>DbContext --output-dir Persistence/Migrations` command, and the operations the generated migration should contain (`AddColumn`, `CreateIndex`, …), each with its `Down` reverse. **Never touch `src/` here.** `implement-tasks` applies the change set and generates the migration when it runs the persistence task; EF stamps the timestamp then. The rules:
    - **Greenfield (default):** a new module's `DbContext` gets an `InitialCreate` migration; a new entity in an existing module gets one `Add<Entity>` migration.
    - **Brownfield (`--mode brownfield`):** diff vs the model snapshot; plan only the changed properties, indexes and tables.
    - **Index on a large existing table:** note `IsCreatedConcurrently()` and that concurrent index creation can't run inside a transaction, so the generated migration must be checked.
    - **Index EF can't express** (e.g. `lower(Name)` for a case-insensitive unique name): plan it as `migrationBuilder.Sql(...)` in `Up` with the matching `DROP INDEX` in `Down`, or as a stored computed column with a unique index; record the choice.
    - **New required column on existing table / rename / drop:** emit the 3-step expand → backfill → contract sequence (separate migrations); data steps are `migrationBuilder.Sql(...)` the user reviews.
    - **Feature spanning several modules** (e.g. deleting an Event also removes its Attendees): one Migration plan entry per module, each with its own `DbContext` and migration; the link between them is an integration event (`EventDeleted`), never a shared migration.

11. **Seeds (3 buckets).**
    - **Reference data every environment needs** (lookup values) → `HasData` in the EF configuration, so it travels with the migration; fixed UUID v7 ids.
    - **Development data** → `SeedDevelopmentDataAsync` in `{Module}DatabaseInitializer`: idempotent (insert only the missing rows), fixed v7-shaped GUIDs (e.g. `01a1ca7a-ae00-7b0f-9c06-2cc1ea1f1255`), owned data uses `DevelopmentAccount.Id`.
    - **Test fixtures** → **NOT** in migrations or the dev seed. Tests build entities through the domain `Create` factory (or a small builder in `tests/SeatingPlanner.Modules.{Name}.Tests`), documented under "Test fixtures" in `data-model.md`.
    - **PII guard (hard):** no real-looking email / name / phone / address in any seed — use `admin@example.test`, `user-<uuid>@example.test`, `Test User`.

12. **Drift detection (always; `--drift-only` short-circuits to here) — keeps the model in sync with PRD + SAD.** Two checks:
    - **Schema-vs-source drift:** if the domain layer exists, run `dotnet ef migrations has-pending-model-changes --project src/SeatingPlanner.Modules.<Module> --startup-project src/SeatingPlanner.MigrationService --context <Module>DbContext` (in the Claude Code sandbox, `dotnet build -m:1` first and add `--no-build`), then map each property to a snapshot column and report `property-without-column` / `column-without-property` / `type-mismatch` / `nullability-mismatch`; **propose fixes** in the audit report (for the user to review — they enter the Migration plan only when accepted).
    - **Model-vs-spec drift:** cross-check `data-model.md` against PRD §5 Acceptance criteria + `sad.md` §5 Building block view — flag any entity/relationship in the PRD/SAD with no table, and any table with no PRD/SAD origin. Record both in the audit report.

13. **Breaking changes — 3-step decomposition.** If a rename / drop / re-type is described:
    - Phase 1: add the new property nullable + dual-write from **app code** (not a DB trigger — DB stays dumb).
    - Phase 2: batched backfill (`migrationBuilder.Sql(...)` for a small table, a one-off script for a large one; ETA + resumability — write a one-page `backfill-<column>.md` companion).
    - Phase 3: drop the old property. Each phase = separate EF migration = separate PR = separate deploy.

14. **Self-check (4 mandatory).** For the staged Migration plan:
    - **Naming.** PascalCase entity, property and migration names; plural `DbSet` names.
    - **Down reversibility.** Every planned operation lists its `Down` reverse (`AddColumn` ↔ `DropColumn`, `CreateIndex` ↔ `DropIndex`, `CreateTable` ↔ `DropTable`); every `migrationBuilder.Sql(...)` in `Up` has a matching statement in `Down`.
    - **Reference indexes.** Every id property a query filters on has an index: EF adds one for a same-schema FK; another context's id (no FK) needs its own `HasIndex`.
    - **Forbidden features.** Grep the plan for `HasCheckConstraint`, `HasDefaultValue`, `HasDefaultValueSql`, `CREATE TRIGGER`, `UseIdentity`, `UseHiLo`, and a `HasForeignKey` or navigation to another module's entity. Fail with line numbers.
    Any failure → fix or surface to the user (no silent commit).

15. **Audit report** `docs/features/<slug>/_audit/data-model-<date>.md`:
    - **Generated files:** `data-model.md` with its Migration plan. State plainly: «the EF change set is **staged** in `data-model.md` — nothing under `src/` changed; `implement-tasks` applies it and runs `dotnet ef migrations add`».
    - **Convention divergences:** where the module's existing code differs from the defaults (e.g. «`Events` has a uniqueness rule without a unique index — added to the plan» or «`Attendee` has no `UpdatedOn`; this feature only adds attendees, so I left it out»).
    - **Drift findings:** schema-vs-source (with fix proposals) + model-vs-spec.
    - **Breaking changes decomposed:** any 3-step sequence planned.
    - **TBDs:** every `<!-- TBD -->` in `data-model.md` with file:line.

16. **Propose commit + handoff.** Stage the files by name (`docs/features/<slug>/data-model.md`, the audit report, and `.claude/rules/migrations.md` if step 2 wrote it) and propose the commit `07: data model for <slug>` — **do not run `git commit`**: the user reviews the staged files first. Never push. Then **emit the stage-handoff block** per [`../_shared/handoff.md`](../_shared/handoff.md) — *What I did* (the design doc with its Migration plan, plus the staged-not-applied note) + *Review* (`docs/features/<slug>/data-model.md`, especially § Migration plan) + *Run next* (`/clear`, then `/sdlc:api-forge <slug>`).

## Questions for discussion

- Aggregate roots — what owns what?
- Where does the user explicitly want `UpdatedOn` (overriding the immutable-first default)? Surfacing this is mandatory; the skill never adds `UpdatedOn` silently.
- Which aggregates are edited concurrently and need the `xmin` row version?
- Soft delete or hard delete + audit? Hard delete is the default; the skill needs an explicit override.
- Indexes — any "just in case" the user wants despite no concrete query?
- JSONB usage — confirm each candidate column.
- For breaking changes — does the user accept 3-step decomposition, or is there a maintenance window?

## Definition of Done

- `data-model.md` exists with ER + every entity + every index carrying a query justification + a Migration plan entry per module; the `erDiagram` parses.
- For every entity/change, the Migration plan names the entity changes, the EF configuration, the migration name with its `dotnet ef` command and the expected operations with their `Down` reverses — **nothing under `src/` changed** (that's `implement-tasks`'s step). The plan follows the defaults (EF code-first, `CreatedOn`-only, hard delete, a unique index per uniqueness rule, no `HasCheckConstraint`/trigger/DB default/cross-schema FK).
- All 4 self-checks pass (naming, down reversibility, reference indexes, forbidden features).
- Audit report written (with the staged-not-applied note); drift report (schema-vs-source with fix proposals, plus model-vs-spec) if drift was detected.

## Anti-patterns

- **Changing entities, `DbContext` or migrations under `src/` at design time.** That puts a half-designed model where the next build and MigrationService run (CI, a teammate's `dotnet run`, a deploy) can apply it before the feature is built or reviewed. Stage it in `data-model.md`; `implement-tasks` applies it when the code that needs it is actually being written.
- **Business defaults in DB** (`HasDefaultValue("Draft")`). The domain factory sets every value, `CreatedOn` included.
- **`HasCheckConstraint` on business invariants / triggers / stored procedures.** Invariants live in the `Create` factory and the handlers; DB stays dumb.
- **Index "just in case" without a concrete query.** Each index costs write performance.
- **Unbounded strings everywhere.** Bounded strings → `HasMaxLength` from a `const` on the entity.
- **PK from a DB identity or sequence.** `Guid.CreateVersion7()` in the factory — no blocking on an insert sequence.
- **Adding `UpdatedOn` silently.** Immutable-first; `UpdatedOn` is opt-in per entity, surfaced and justified.
- **A uniqueness rule checked only in the handler.** A race slips through; add the unique index (ADR-0004).
- **One mega-migration with 5 unrelated changes.** Rollback becomes all-or-nothing. Split.
- **Dropping a column before deploying new code.** Breaks running Server instances between phases. Always 3-step.
- **Real-looking PII in seeds** (Gmail / .ua emails, home addresses). Use `example.test`.
- **A FK or navigation into another module's schema.** Use a plain id; clean up through an integration event (ADR-0003, ADR-0004).
- **Hand-written SQL migration files** (`*.up.sql` / `*.down.sql`). They duplicate the model EF already holds — the option ADR-0004 rejected.
- **Reading the schema from a live database.** The design stage needs no database; read the model snapshot.
- **Writing `rules/migrations.md` without asking.** It changes every later session; add it only on the user's yes.
- **Committing the stage's output, or writing it on the previous stage's branch.** Work on `feature/<slug>-data-model`; stage the files and propose the commit — the user reviews first.

## Templates

→ [`./templates/data-model.md`](./templates/data-model.md) — output structure for the design doc.
→ [`./templates/rules-migrations-baseline.md`](./templates/rules-migrations-baseline.md) — baseline `.claude/rules/migrations.md`, added at step 2 when missing and the user agrees.
→ `~/.claude/plugins/marketplaces/sdlc/plugin/skills/_shared/mermaid-check.md` (the `sdlc` plugin's) — validate the `erDiagram` after writing it.
→ [`../_shared/handoff.md`](../_shared/handoff.md) — the stage-handoff block emitted at the end (step 16).

## Example invocation

> **User:** "data model for events"
>
> **Skill behavior:**
> 1. `test -f docs/features/events/PRD.md && test -f docs/features/events/sad.md` → OK. `git switch -c feature/events-data-model`.
> 2. `.claude/rules/migrations.md` missing → shows the baseline and asks; the user says yes → written.
> 3. Reads `docs/architecture-map.md` Conventions → the Events module owns schema `events`; migrations live in `src/SeatingPlanner.Modules.Events/Persistence/Migrations/`, are added with `dotnet ef migrations add … --context EventsDbContext` and applied by the MigrationService. Records this as an apply-time hint; does NOT touch `src/`.
> 4. Reads the PRD (an Event has an owner, a name, an optional date and location; the name is unique per owner; a stale save is refused), sad.md §5 (`Domain/Event.cs + OwnerId, Date (DateOnly?), Location (string?)`), §6 sequences (create under the owner's advisory lock; list my events; save details only if the row still has the version the client read). Brownfield: `EventsDbContextModelSnapshot.cs` has `Events(Id, Name)`.
> 5. Aggregate roots: Event is the root; Attendees refer to it by `EventId` from their own context (no FK).
> 6. PK: `Guid.CreateVersion7()`, unchanged.
> 7. Properties: `OwnerId Guid` required (the account is another context — no FK); `Name` `HasMaxLength(100)` (PRD: 3–100 characters after trim); `Date DateOnly?` → `date`; `Location string?` `HasMaxLength(200)`; `CreatedOn` (UTC, set by `Create`); `uint Version` row version (`xmin`, stale save → 409). No `UpdatedOn` (the PRD doesn't need it), no check constraint, no DB default.
> 8. Indexes: a unique index on `(OwnerId, lower(Name))` — serves "is this name already taken by this owner?" and, because it starts with `OwnerId`, also "list my events" (filter by owner). No other index.
> 9. Writes `docs/features/events/data-model.md` (ER with the `EVENTS` entity, its entity table, the indexes table, the Migration plan). `erDiagram` validated per mermaid-check.
> 10. Migration plan, Events module: `Event` gets `OwnerId`, `Date`, `Location`, `CreatedOn`, `Version` and the new guards in `Create`; `EventsDbContext` gets the max lengths, `IsRowVersion()` and the index; migration `AddEventOwnerAndDetails` with its `dotnet ef` command. Expected operations: `AddColumn` × 4 (`Version` maps to the `xmin` system column, so no column is added), `migrationBuilder.Sql("CREATE UNIQUE INDEX …")` with `DROP INDEX` in `Down` (EF can't express `lower(Name)`). **Nothing under `src/` changed** — `implement-tasks` applies it later.
> 11. Seeds: the dev seed keeps its five events, now owned by `DevelopmentAccount.Id` with dates covering every band of the list, plus one event of a second fixed account (SAD §5). Test fixtures: tests use `Event.Create(...)`. PII guard satisfied.
> 12. Drift: `has-pending-model-changes` → none before the change; model-vs-spec → every PRD/SAD entity has a table, no orphan tables.
> 13. Breaking change: `OwnerId` and `CreatedOn` are new required columns on an existing table → add nullable, backfill the existing stub rows (`OwnerId` = `DevelopmentAccount.Id`, Development-only data per SAD §5; `CreatedOn` = the migration time), make them required.
> 14. Self-check: 4/4 pass — PascalCase names, every operation has its `Down`, `OwnerId` is indexed through the unique index, no forbidden features.
> 15. Audit report `_audit/data-model-2026-12-13.md`: «staged in `data-model.md`, nothing under `src/` changed — `implement-tasks` applies it»; flags «the 3 steps for `OwnerId` and `CreatedOn` sit in one migration because the table holds only Development data — the default is one migration per phase»; no drift; no TBDs.
> 16. Stages `data-model.md`, the audit report and `.claude/rules/migrations.md`; proposes the commit `07: data model for events` without running it; emits the stage-handoff block → next `/sdlc:api-forge events`.