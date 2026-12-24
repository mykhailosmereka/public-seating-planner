---
paths:
  - "src/SeatingPlanner.Modules.*/Domain/**"
  - "src/SeatingPlanner.Modules.*/Persistence/**"
---
# Migration rules — baseline

<!-- Bootstrapped by .claude/skills/design-data-model. Edit freely. -->
<!-- These rules are an opinionated default — see "Defaults" in SKILL.md. Module layout, the
dotnet ef command and the data rules of ADR-0004 are in backend-modules.md; not repeated here. -->

## Filenames

- EF generates `Persistence/Migrations/{yyyyMMddHHmmss}_{Name}.cs`; never hand-write SQL migration files.
- `{Name}` is a PascalCase verb phrase (`AddEventOwnerAndDetails`); one migration per module per change.
- Reason: EF stamps the timestamp, so parallel branches don't collide on a number; a conflicting model snapshot shows up at merge.

## Hard rules (DB as dumb storage)

- No `HasCheckConstraint` on business invariants.
- No triggers, no stored procedures.
- No DB defaults (`HasDefaultValue`, `HasDefaultValueSql`); the domain factory sets every value, `CreatedOn` included.
- No FK or navigation into another module's schema; use a plain id.
- Business logic lives in app code.

## Required constraints

- Every id property a query filters on has an index (EF adds one for a same-schema FK; another context's id needs `HasIndex`).
- Every string property has `HasMaxLength` from a `const` on the entity, unless it is long text or a URL.
- Every `migrationBuilder.Sql(...)` in `Up` has a matching statement in `Down`.
- Review the generated SQL with `dotnet ef migrations script` before committing a migration.

## Defaults

- Audit columns: `CreatedOn` (UTC `DateTimeOffset`) only. `UpdatedOn` is opt-in per entity (must be justified — usually means an audit-log or event-sourcing alternative was rejected).
- Soft delete: NOT used. Hard delete + a `{Entity}Deleted` integration event for other contexts; audit table if business requires history.
- Naming: EF defaults — PascalCase plural tables from the `DbSet`, PascalCase columns, `IX_{Table}_{Columns}` indexes.
- Dates: instants are UTC `DateTimeOffset`; calendar days are `DateOnly` (`date`).
- JSONB: only for semantically opaque payload (settings, metadata), `HasColumnType("jsonb")`. Structured fields → first-class columns.

## Zero-downtime patterns (mandatory for tables with production data)

- New required column → 3-step (add nullable → backfill → make required).
- New index on a large existing table → consider `IsCreatedConcurrently()` (Npgsql); concurrent index creation can't run inside a transaction, so check the generated migration.
- Rename / drop column → 3-step (add new + dual-write in app code → backfill → drop old). Each phase = separate migration + PR + deploy.

## Seeds

- **Reference data** every environment needs: `HasData` in the EF configuration, fixed UUID v7 ids.
- **Development data**: `SeedDevelopmentDataAsync` in `{Module}DatabaseInitializer`, idempotent, fixed GUIDs, owned by `DevelopmentAccount.Id`.
- **Test fixtures**: NOT in migrations or the dev seed. Tests use the domain `Create` factory (or a builder in the module's test project).
- **PII guard**: no real-looking emails / names / addresses. Use `admin@example.test`, `user-<uuid>@example.test`, `Test User`.

## Out of scope

- Multi-DB (read replicas, sharding).
- Partitioning.
- Materialized views.

These are perf / scale topics, not contract topics. Owned by SRE / DBA, decided per-project with a separate ADR.