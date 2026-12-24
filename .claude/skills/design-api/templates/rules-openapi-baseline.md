---
paths:
  - "src/SeatingPlanner.Modules.*/Features/**"
  - "src/frontend/apps/web/src/features/**/api.ts"
  - "docs/features/*/contracts/**"
---
# API contract rules — baseline

<!-- Bootstrapped by .claude/skills/design-api on the first HTTP run. Edit freely. -->
<!-- These rules are an opinionated default — see "Defaults" in SKILL.md. A team edit here, or an ADR, is the only way to deviate; design-api reads this file on every run and records deviations in api-sync-report.md. -->

## Where the contract lives

- `docs/features/<slug>/contracts/openapi.yaml` is the source of truth for the HTTP surface. Handlers, clients, mocks and contract tests follow it — never the other way round.
- The contract is **derived** (`data-model.md` + `sad.md` §6 sequences + `PRD.md` AC) by `/design-api <slug>`. After a hand edit or an upstream change, run `/design-api <slug> --reconcile` so `api-sync-report.md` stays true.
- `info.version` bumps only with an explicit line in `docs/features/<slug>/CHANGELOG.md`, never silently.

## Hard rules

- OpenAPI **3.1.0**. Nullability via `type: [string, null]`; `nullable: true` (3.0 style) is forbidden.
- Every error response is ProblemDetails (`application/problem+json`): `TypedResults.ValidationProblem` keyed by the camelCase request field for 400, `TypedResults.Problem` for the rest — never free text like `{"error": "failed"}`.
- The handler returns exactly the statuses the contract lists. If one operation returns the same status for two reasons, agree with the user how the client tells them apart.
- Shared types via `$ref` only; no inline duplicated schemas.
- No `additionalProperties: true` on response shapes. Exception only by ADR (e.g. a polymorphic payload) and noted in the report.
- No real PII in `example` blocks: `<name>@example.test`, `Test Attendee`.

## Defaults

- Paths are `/api/<resources>` with no version; changes are additive only. Versioning is decided when the mobile app starts.
- `BearerAuth` global; only share links are public and declare explicit `security: []` (ADR-0005).
- Lists paginate with `?page=&pageSize=` (default 25, max 100), wrapped in `{items, page, pageSize, totalCount}`. A short list may stay unpaged when the SAD says so.
- JSON keys camelCase. Schema names use the domain language of `data-model.md` (`Event`, `CreateEventRequest`) — not a C# or EF type name, not a database error.
- `operationId` = the slice's `WithName` (`UpdateEvent`), tag = the module (`Events`), path = `/api/{module}`.
- An entity with a row version returns `version` (integer); its update request sends it back in the body, and an older version → `409` with nothing saved.
- An `Idempotency-Key` header only when the PRD, the SAD or an ADR asks for safe client retries (state how long a key is remembered).
- Statuses: `400` validation, including a duplicate name; `401` no/invalid token; `404` not found or someone else's data (never `403`, ADR-0007); `409` limit reached, stale save or read-only event; `429` rate limit; `5xx` server.

## Checks

- Optional: `REDOCLY_TELEMETRY=off pnpm dlx @redocly/cli lint docs/features/<slug>/contracts/openapi.yaml`. It downloads the tool and is not part of `dotnet cake --target=lint`.
- A change to the contract and the matching handler/client land in the same PR, with `api-sync-report.md` re-run (`--reconcile`) and its `**Verdict:**` at `PASS` or `PASS (with deferrals)`.
