## Stack
- Backend: .NET 10 (LTS), orchestrated with .NET Aspire
- Frontend: React + Vite SPA in a pnpm/Turborepo workspace, shadcn/ui (Base UI) + Tailwind CSS 4
- Database: PostgreSQL
- Planned, not yet in code: AWS (cloud) and Anthropic Claude API (AI). There are no SDKs or clients for them yet.

## Architecture
- Modular monolith: each module owns its data and exposes a narrow public contract; no cross-module access to another module's internals or tables.
- Vertical slices: organise code by feature, not by technical layer.

@ARCHITECTURE.md

### Dependency rule
- Allowed: a module project → `SeatingPlanner.Shared`, its own `SeatingPlanner.Modules.{Name}.Contracts`, other modules' `*.Contracts`. A `*.Contracts` project → the BCL and `SeatingPlanner.Shared` only. Hosts (`Server`, `MigrationService`) → module projects and `Shared`. `Shared` → packages and frameworks only, never a module.
- Forbidden: a module → another module project, its types or its tables/schema; a `*.Contracts` → EF Core, ASP.NET Core, packages or a module project; `Shared` → domain code; feature code in a host.
- Cross-module calls go through query interfaces in the provider's `*.Contracts` (ADR-0002); reactions go through integration events (ADR-0003); the caller's account comes from `ICurrentAccount` (ADR-0005).
- Frontend: `apps/web/src/features/{feature}` imports only its own files; `apps/web/src/pages/` composes features (ADR-0006).
- Enforced by `tests/SeatingPlanner.Architecture.Tests` (backend) and ESLint `no-restricted-imports` (frontend, `apps/web/eslint.config.js`); both run in `dotnet cake --target=lint`.

### Layout (`src/`)
- `SeatingPlanner.AppHost` — Aspire orchestration: postgres → `migrations` → `server` (`WaitForCompletion(migrations)`) → `webfrontend`.
- `SeatingPlanner.MigrationService` — worker that runs every `IModuleDatabaseInitializer` (migrate, plus seed in Development) then exits; non-zero exit blocks Server startup.
- `SeatingPlanner.Server` — composition root only: calls `builder.Add{Module}Module()` and `api.Map{Module}Endpoints()` under `/api`. No feature code here.
- `SeatingPlanner.Modules.{Name}` — one project per module (reference implementation: `Modules.Events`).
- `SeatingPlanner.Modules.{Name}.Contracts` — the module's public contract: query interfaces, DTOs, integration-event records; no EF/ASP.NET/logic (ADR-0002). Every context folder has a `README.md`; folders for contexts not built yet hold only that README.
- `SeatingPlanner.Shared` — cross-cutting infrastructure only (`AddModuleDbContext`, `IModuleDatabaseInitializer`); no domain code.
- `SeatingPlanner.Shared` also holds the integration-event transport (`IntegrationEvents/`: `IEventPublisher`, `IIntegrationEventHandler<T>`, dispatcher, `AddIntegrationEvents()`) and `Identity/ICurrentAccount`.
- `frontend` (`src/frontend`) — pnpm workspace run by Turborepo: `apps/web` (Vite + React + TS SPA, Aspire resource `webfrontend`) and `packages/ui` (`@workspace/ui`: shadcn/ui components, Tailwind theme in `src/styles/globals.css`). Add components with `pnpm dlx shadcn@latest add <name> -c apps/web`.

### Tests
- Every new or changed feature slice and domain rule ships with unit tests in the same change; a feature is not done until its tests pass.
- Test projects: `tests/SeatingPlanner.Modules.{Name}.Tests` per module, `SeatingPlanner.Architecture.Tests` (module boundaries), `SeatingPlanner.Shared.Tests`, `SeatingPlanner.Server.Tests`; shared helpers in `SeatingPlanner.Testing`.

### Docs
- `SPEC.md` — goals, non-goals, key decisions and acceptance criteria of the first version.
- `ARCHITECTURE.md` — short architecture summary (imported above); `docs/architecture-map.md` — the full map (foundation, module inventory, conventions, tech debt).
- `docs/bc-map.md` — bounded contexts, vocabulary, integration events; `docs/adr/` — architecture decisions (`0001`–`0008`).
- `docs/features/{slug}/` — per-feature artifacts; the foundation plan is `docs/features/_scaffold/tasks/tasks.json`.
- `docs/running-tests.md` (Docker / sandboxed PostgreSQL), `docs/claude-code-lsp.md`, `docs/next-steps.md`; conventions in `.claude/rules/*.md`.

## Dependencies
- Only permissive open-source licenses (MIT, Apache-2.0, BSD, ISC, PostgreSQL, 0BSD, BlueOak, CC0, and OFL-1.1 for fonts; MPL-2.0 is acceptable when unmodified). No commercial, dual-licensed/source-available, or copyleft (GPL/AGPL/LGPL/SSPL/BUSL) packages, including transitive ones.
- Known commercial-license traps to avoid: MediatR, AutoMapper, MassTransit (v9+), FluentAssertions (v8+), Duende IdentityServer, ImageSharp, QuestPDF (above revenue threshold), EPPlus (v5+), AG Grid Enterprise, MUI X Pro/Premium, Highcharts, Kendo/Telerik, DevExpress, Syncfusion.
- Before adding a package, check its license (and its latest version's license); if unsure, ask. After adding or updating one, run `node tools/check-licenses.mjs` (frontend: after `pnpm install`, it reads `src/frontend/node_modules/.pnpm`). Reviewed packages without an SPDX license id go in `tools/license-exceptions.json`, keyed by `name@version`.
- Commit each changed `packages.lock.json` (and `src/frontend/pnpm-lock.yaml`) with the package change. Pin container images used in code or tests by digest (`image:tag@sha256:...`).

## Commands
- Run everything: `dotnet run --project src/SeatingPlanner.AppHost`.
- Cake (`build.cake`, local tool in `.config/dotnet-tools.json`; run `dotnet tool restore` once): `dotnet cake --target=dev` (AppHost), `dotnet cake --target=test` (build + backend and frontend tests; the default; runs `pnpm install --frozen-lockfile` first when `src/frontend/node_modules` is missing), `dotnet cake --target=lint` (architecture tests, `pnpm lint`, `pnpm format:check`, `dotnet format --verify-no-changes`, license check). CI: `.github/workflows/ci.yml`. Environment variables: `.env.example`.
- Cake options: `--msbuild-args="..."` (extra MSBuild switches for restore/build/run) and `--sandboxed` (Claude Code sandbox only: tests via `tools/run-tests-sandboxed.sh`, `dotnet format` skipped).
- Run backend tests: `dotnet test --solution src/SeatingPlanner.slnx` (or `--project tests/<TestProject>`). Needs Docker for database-backed tests, unless `SEATINGPLANNER_TEST_POSTGRES` points at a test server (setup: `docs/running-tests.md`).
- Frontend (`src/frontend`, pnpm via `packageManager`; root scripts run every package through Turborepo): `pnpm install`, `pnpm test` (Vitest + React Testing Library, jsdom), `pnpm lint`, `pnpm typecheck` (`tsc -b`), `pnpm build` (`tsc -b && vite build`), and Prettier: `pnpm format` (write) / `pnpm format:check` (`.prettierrc`: width 80, double quotes, no semicolons, LF, `prettier-plugin-tailwindcss`). Run one package with `pnpm --filter web <script>`.

## Git
- Never push without explicit approval.
- Never commit without explicit approval, except the commits an SDLC skill makes on a feature branch while it runs (e.g. `/create-prd` commits each PRD section). Invoking the skill is the approval; such skills never commit on `main` or `release/*`.
- No direct commits to `main` or `release/*`; use a branch and PR. Branch names: `feature/{short-description}`, `bugfix/{short-description}`, `hotfix/{description}`, `release/{version}`, `chore/{description}` (non-code task, e.g. `chore/update-dependencies`).
- `hotfix/*` branches target `main`.
