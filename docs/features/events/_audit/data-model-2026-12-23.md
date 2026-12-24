# Data model audit — events, 2026-12-23

## Generated files
- `docs/features/events/data-model.md`, including its Migration plan. The EF change set is **staged** in `data-model.md`: no code under `src/` changed; `implement-tasks` applies it and runs `dotnet ef migrations add`.
- `.claude/rules/migrations.md`, from the skill's baseline, approved by the user on 2026-12-23.

## How the plan was checked
The entity, the EF configuration and the edited migration were built in a throwaway copy outside the repo with `dotnet-ef`:
- The build passed, and `dotnet ef migrations script` gave the expected SQL in both directions: four `ADD` columns, the backfill, two `SET NOT NULL`, the unique index; `Down` drops the index and the four columns. Neither direction has SQL for `xmin`.
- `has-pending-model-changes` reported none after the migration.
- **Not checked:** the SQL was not run against PostgreSQL, because no test server is configured in this session (`SEATINGPLANNER_TEST_POSTGRES` is not set). The module's tests will run it when `implement-tasks` applies the plan.

## Convention divergences
- **`CreateEvent` checks name uniqueness without a unique index**, and across all owners. The plan adds the index per owner (ADR-0004); the slice's query changes with it.
- **`Event` has no `CreatedOn`**, unlike `Attendee`. The plan adds it.
- **No `UpdatedOn`**, although `Event` is editable: the PRD doesn't need it. Say so if you want it.
- **The steps for `OwnerId` and `CreatedOn` sit in one migration** instead of three phases, because the table holds only Development data.
- **The generated migration needs a hand edit**: EF's own version would leave DB defaults and an all-zero owner on existing rows.

## Drift: schema vs source
- Events: no pending model changes; `Id` and `Name` match the snapshot in type, length and nullability.
- Attendees: no pending model changes.
- No fixes proposed.

## Drift: model vs spec
- Every entity in PRD §5 and SAD §5 has a table, and every table has an origin in them.
- **`CreatedOn` was not in SAD §5.** It comes from the repo convention and the PRD §7 KPI. Resolved: added to SAD §5.
- **"Holds no personal data" was out of date.** `docs/bc-map.md` § Events and `src/SeatingPlanner.Modules.Events/README.md` said that events hold none, while PRD §6.1 and SAD §2 treat name and location as confidential personal data. Resolved by the user's decision: both labels stay, and the bc-map and the README now say so.

## Breaking changes decomposed
- `OwnerId` and `CreatedOn` (new required columns): add nullable → backfill → make required, in one migration (reason above).

## Self-check
| Check | Result |
|---|---|
| Naming | pass: PascalCase properties and migration name, plural `Events` |
| Down reversibility | pass: every added column and the raw SQL index have a reverse; the backfill's columns are dropped |
| Reference indexes | pass: `OwnerId` leads `IX_Events_OwnerId_LowerName` |
| Forbidden features | pass: no check constraint, trigger, DB default, identity or HiLo key, or cross-module foreign key |

## TBDs
None.
