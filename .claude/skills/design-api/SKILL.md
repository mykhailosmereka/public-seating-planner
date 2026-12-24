---
name: design-api
description: >
  Use to derive the API contract for a feature — an OpenAPI 3.1 document at
  docs/features/{slug}/contracts/openapi.yaml plus a drift/sync report
  (api-sync-report.md with an explicit Verdict: PASS | PASS (with deferrals) | FAIL
  and a 5-point drift checklist), events.md for the integration events the feature
  publishes or handles, and — on the HTTP path, first run only, if the user agrees —
  a baseline .claude/rules/openapi.md so later code follows the same API conventions.
  Triggers on "api for {slug}", "openapi for {slug}",
  "API contract for {slug}", "lock the interface for {slug}", "integration events for {slug}",
  "/design-api {slug}", "describe the endpoints for {slug}".
  The contract is never hand-written: it is a derived function of data-model.md (typed
  fields + constraints), sad.md §6 sequence diagrams (error branches, async actors), and
  PRD.md acceptance criteria.
  Hard gate: docs/features/{slug}/PRD.md. data-model.md is recommended but optional —
  without it the skill derives from the PRD and the sequences only and lists the
  unconfirmed fields under unresolved_origins in the sync report.
triggers:
  - /design-api
stage: "10"
---

# Skill: design-api

Projects the upstream artifacts into one **interface contract**. By default that's an HTTP/OpenAPI contract. The **contract form** follows from the surface(s) — the kinds of app the feature targets — that `architecture-design` declared in `sad.md` frontmatter `target_surfaces`, **read here, not re-derived** (→ the `sdlc` plugin's `_shared/surfaces.md`: `~/.claude/plugins/marketplaces/sdlc/plugin/skills/_shared/surfaces.md`). The contract forms:

- **HTTP / REST** (default) → `contracts/openapi.yaml` (OpenAPI 3.1) + `api-sync-report.md`.
- **Integration events** (the feature publishes or handles any, [ADR-0003](../../../docs/adr/0003-in-process-integration-events.md)) → `contracts/events.md`, next to the OpenAPI contract, or alone when the feature has no endpoints.
- **No external interface** (pure internal logic) → **skip** with a one-line note in the report; go straight to `break-tasks`.
- **CLI, library / SDK, gRPC** → not covered: SeatingPlanner has none. If `target_surfaces` names one, STOP and point to the plugin's `/sdlc:api-forge <slug>`.

Whatever the form, the contract is **derived from `data-model.md` + the sad.md §6 sequences + the PRD's AC, never typed by hand** — generation that diverges from the model or the sequences is the bug this skill exists to catch. The rest of this file details the HTTP path (the common case); the same derive → drift-check → reconcile loop applies to `events.md`.

This skill keeps only its own machinery. How much to produce (XS/S: one resource; M and larger: all of them; `events.md` only with integration events) follows the **size matrix** → [`../_shared/size-matrix.md`](../_shared/size-matrix.md).

## Owner

Backend Lead (drives the interface). The PM confirms each endpoint maps to a real user story; a frontend / consumer engineer is the first reader — the contract is locked before they start integration.

## Inputs

Numbering in this skill: `§1`, `§4` and `§5` are sections of the PRD (Context, User stories, Acceptance criteria), `§6` is the Runtime view of `sad.md`, and "step N" is a step of the Protocol below.

- `<slug>` — same feature slug used by every earlier stage.
- **Gate (hard-refuse if missing):** `docs/features/<slug>/PRD.md`. It is the source of user stories and acceptance criteria; without it the endpoint list would be invented. If absent → STOP and point: «run `/create-prd <slug>` first».
- **Recommended:**
  - `docs/features/<slug>/data-model.md` — strongest source of typed fields and constraints. Present → a run **with data model** (typed contract). Absent → a run **without data model** (PRD/sequence-derived contract with an `unresolved_origins` block).
  - `docs/features/<slug>/sad.md` §6 — the Mermaid `sequenceDiagram` blocks. Their `alt`/`else` branches become error `responses`; a `<message-bus>` participant (the in-memory integration-event channel) seeds `events.md`. Absent → note the gap and still generate.
- **Existing endpoints (always read):** `src/SeatingPlanner.Modules.{Name}/Features/*/*.cs` and the route group in `{Name}Module.cs` — what the module returns today. The contract extends it.
- **Optional (auto-detected, enrich when present):**
  - `docs/features/<slug>/adr/*.md` — architecture decisions that override defaults (versioning, error format, auth scheme).
  - `docs/features/<slug>/CONTEXT.md` — glossary terms become schema names verbatim.
  - **Existing `contracts/openapi.yaml`** — if present, diff and update in place, never rewrite it from scratch.
  - `docs/features/<slug>/.size` — depth hint. Absent → default to M (full surface).

If any recommended/optional input is missing, the skill still generates a usable contract. The `api-sync-report.md` flags which enrichment was skipped and why it would have helped.

## With or without data model

The skill checks whether `data-model.md` exists and tells the user which kind of run this is.

### With data model — data-model.md exists (preferred)

Contract is **derived** from the model. Every field has an `origin` in a typed entity. `maxLength` traces back to the model's `HasMaxLength(N)`. Minimum lengths, patterns and allowed values come from the PRD, because the database has no check constraints ([ADR-0004](../../../docs/adr/0004-schema-per-module-ef-core.md)). Errors derive from constraints too: a unique index → 400 keyed by the field, an `xmin` row version → 409 for a stale save. `unresolved_origins` is **empty**.

Drift check verifies field-by-field alignment. Drift here means model and contract disagree on form — human resolves which artifact is right. Only a run with data model can reach a plain `PASS` verdict.

### Without data model — data-model.md missing (fallback)

Contract is **inferred** from the PRD §4 user stories, the PRD §5 acceptance criteria and the `sad.md` §6 sequence diagrams. Types are less precise (`string` without `maxLength`, no enum patterns yet). Errors derive from `alt`-blocks in sequences, not from constraints.

`unresolved_origins` lists every field whose origin is "inferred from PRD/sequence, needs confirmation when data-model.md arrives". This is **not an error** — it is **declared incompleteness**, visible to the team. Because something is always parked, the report of a run without data model reads `PASS (with deferrals)` at best, never plain `PASS`.

### Reconcile (`--reconcile` flag)

Run `/design-api <slug> --reconcile` after an upstream artifact changed, most often when `data-model.md` arrives after a run without data model. It re-reads all inputs, tightens the types, and surfaces any field that **had** an inferred origin but **now disagrees** with the model — that is real drift, not stale incompleteness. Steps: [`./references/drift-check.md`](./references/drift-check.md), "Reconcile semantics".

`info.version` is never bumped silently; the user bumps semver explicitly with a line in `docs/features/<slug>/CHANGELOG.md`.

## Defaults

Fixed minimum, not invented per feature; an `adr/*.md` overrides any of them and the report records "deviation by ADR-NNNN". If the user agrees, the same defaults are written once into the repo as `.claude/rules/openapi.md` (protocol step 2, from [`./templates/rules-openapi-baseline.md`](./templates/rules-openapi-baseline.md)) so that the handlers, clients and tests written later follow the contract's conventions, not only the contract itself.

| Topic | Default | Rationale |
|---|---|---|
| OpenAPI version | `3.1.0` | JSON Schema 2020-12 reused by JSON validators; native webhooks; `nullable` via `type: [string, null]`. |
| Error response shape | ProblemDetails (`application/problem+json`) for every error | What ASP.NET Core and this repo's handlers return (`docs/architecture-map.md`, decision 6). |
| Validation errors | 400 `ValidationProblem`: `errors` keyed by the camelCase request field | The web app shows the message next to the field, e.g. `errors.name`. |
| Pagination for list endpoints | `page` + `pageSize` (default 25, max 100) → `{items, page, pageSize, totalCount}` | Matches `GetAttendees`; lists sort by name, which an id cursor can't do. A short list may stay unpaged when the SAD says so. |
| URL versioning | None: `/api/<resources>`, additive changes only | Versioning is decided when the mobile app starts (`docs/architecture-map.md`, decision 6). |
| JSON names | camelCase properties (`fullName`, `createdOn`) | ASP.NET Core's default, used by every existing endpoint. |
| Authentication | `BearerAuth` global | Only share links are public; they declare explicit `security: []` ([ADR-0005](../../../docs/adr/0005-jwt-bearer-auth-current-account.md)). |
| Someone else's data | 404, the same answer as for an id that never existed; never 403 | Doesn't reveal that the data exists ([ADR-0007](../../../docs/adr/0007-event-access-verdict.md)). |
| Stale saves | An entity with a row version returns `version` (integer), and its update request sends it back in the body; an older version → 409, nothing saved | Visible in the contract; maps to the entity's `Version` property (`xmin`, ADR-0004). |
| Names | `operationId` = the slice's `WithName` (`UpdateEvent`), tag = the module (`Events`), path = `/api/{module}` | Each operation points to its slice in `Features/`. |
| Schema reuse | `$ref` mandatory; inline schemas forbidden | Single source of truth per type — less drift between endpoints. |
| Forbidden | `nullable: true` (3.0 style), real PII in `example`, `/v1` or `?v=2` versioning | They break the conventions above. |

## Protocol

1. **Gate + contract form + read.** `test -f docs/features/<slug>/PRD.md` → fail = refuse with the pointer above. **Determine the contract form — read `sad.md` frontmatter `target_surfaces` FIRST** (architecture-design already declared it; the surface picks the contract form per the `sdlc` plugin's `_shared/surfaces.md`: `backend-service` → OpenAPI, plus `contracts/events.md` for integration events; `worker` → `contracts/events.md`; `cli` / `library-sdk` → not covered, STOP as described above; a UI surface — `web-frontend` / `mobile-app` / `desktop-app` — *consumes* the backend contract, it does not author one). **Fall back to deriving the form** from `docs/architecture-map.md` + the PRD's capabilities **only if the SAD or the field is absent** (a greenfield run where `architecture-design` was skipped). HTTP/REST → the OpenAPI path below (default); event-only → `events.md` with this same derive→drift→reconcile loop; **no external interface** (pure internal logic) → skip to `break-tasks` with a one-line note in the report. Then check whether `data-model.md` exists (a run with or without data model). Print a one-line "found / missing" note for sad.md and data-model.md. Before writing anything, switch to this stage's own branch: `git switch -c feature/<slug>-api-contract` (or `git switch` to it if it exists) — not the previous stage's branch, never `main` or `release/*`.

2. **Rules bootstrap (ask first, HTTP path only).** If `.claude/rules/openapi.md` is absent in the repo root, show the user [`./templates/rules-openapi-baseline.md`](./templates/rules-openapi-baseline.md) and ask whether to add it as `.claude/rules/openapi.md` — it changes how Claude works on every module's endpoints, not just this feature. Write it only on a yes; on a no, go on without it and note that in the report (same mechanism as `design-data-model` → `.claude/rules/migrations.md`). If the file already exists, read it — a team edit there overrides the Defaults table above the same way an ADR does, and the report records the deviation. Skip this step for an event-only feature.

3. **Copy the template.** [`./templates/openapi.yaml`](./templates/openapi.yaml) → `docs/features/<slug>/contracts/openapi.yaml`. If the feature publishes or handles integration events, also [`./templates/events.md`](./templates/events.md) → `contracts/events.md`. Fill `info.description` from PRD §1 (why this API exists).

4. **Derive endpoints + schemas.** First read the module's existing slices and mark every endpoint **new**, **changed** or **unchanged** in the report. A change that breaks an existing client (a removed or renamed field, another type, a new required input) is a finding, because API changes are additive only. Then derive one endpoint (or more) per PRD §4 user story. With data model, every request/response field traces to a `data-model.md` entity column — copy its constraints across (`maxLength` from the model's `HasMaxLength`; minimum length, `pattern` and `enum` from the PRD). Without data model, schemas are derived from PRD field names + sequence message names; `unresolved_origins` is populated. **Never invent a field with no origin in any input** — ask the user where it comes from. `$ref` every shared schema; no inline duplication. Lists paginate with `?page=&pageSize=`, wrapped in `{items, page, pageSize, totalCount}`.

5. **Derive error responses from the sequences.** Each endpoint covered by a §6 flow: turn every `alt … else … end` branch into a `responses` entry. The error body is always **ProblemDetails**. Map each branch to a status: invalid input or a duplicate name → 400 `ValidationProblem` keyed by the field; not found or not yours → 404; a limit reached, a stale save or a read-only event → 409; too many requests → 429. **If one operation would return the same status for two reasons** (e.g. importing attendees: the limit is reached, or the event is archived), stop and ask the user how the client should tell them apart — don't invent an error code. This closes the PRD's usual blind spot — PRD lists the happy path + a couple of errors; the sequences enumerate the authorization and concurrent-state branches the PRD omits.

6. **Integration events + idempotency.** For each message to or from `<message-bus>` in §6, fill an `events.md` entry: the record name in the past tense (`EventDeleted`), its fields, the publisher, the consumers, and what happens when a handler fails. Compare the publisher and the consumers with "Published" and "Consumes" of each context in `docs/bc-map.md`; a mismatch is a finding. An endpoint gets an `Idempotency-Key` header only when the PRD, the SAD or an ADR asks for safe client retries (state how long a key is remembered); publishing an integration event is not a reason for one.

7. **Examples + placeholder data.** Every operation carries a request example + a success example + an error example, using placeholder values only (`<...>@example.test`, `Test Attendee`) — never real PII.

8. **Inline DRIFT CHECK (bidirectional) + write the report.** Compare the generated contract against the read artifacts and write `docs/features/<slug>/contracts/api-sync-report.md` — see [`./references/drift-check.md`](./references/drift-check.md). It opens with a **`**Verdict:**` line** (`PASS` | `PASS (with deferrals)` | `FAIL`, rules in the reference), then holds a field-origins table (one row per `operation.field`: `path | origin | confidence`), the **5-point drift checklist**, `unresolved_origins`, and a `Deferrals` list. Each point is marked ✓, ✓ (deferred: one line) or ✗ (one-line diagnostic). A **core** point (1–3) that fails pauses the run; a **supporting** point (4–5) never blocks on its own, but its gap must be listed. The check runs **both directions**:
   - **sources → contract** (derived correctly?) — points 1–3, *core*: endpoint↔model, error↔repo error form, validation↔constraint.
   - **contract → sources** (is every source covered?) — points 4–5, *supporting*: **4** every `data-model.md` entity is surfaced by ≥1 operation or marked intentionally internal, every PRD §5 AC maps to ≥1 operation/response or is marked **not HTTP** with what covers it (the web app only, a `*.Contracts` interface such as `IEventAccess`, or an integration event), every operation maps to a §4 user story + ≥1 AC; **5** OpenAPI↔sequence — every `sad.md` §6 `alt`-branch has a response, and any error/authorization response the contract needs but no §6 flow shows is a **sequence gap**. A gap here is not an api bug — it's a hole upstream: surface it and offer **Fix the source first**, which re-opens `create-prd` (add the missing AC) or `complete-sequence-diagrams` (draw the missing branch) before the contract is finalized.
   A **finding** is any point marked ✗, or any row of the conflict table below that applies. A failed core point, or 3 or more findings in total, pauses the run — resolve each finding with one of the four actions: Accept as is / Fix the contract / Save as open question / Fix the source first. Never silently edit the sources — surface the mismatch and let the human pick the right artifact (the contract, the PRD's AC, or the sequence). Then set the verdict from what is left: all 5 ✓ and nothing parked → `PASS`; core 1–3 ✓ but something consciously parked (no data model yet, a deferred supporting point, a saved open question, a sequence gap) → `PASS (with deferrals)`; a core point still ✗, 3 or more open findings, or a field with no origin → `FAIL`. **The report is written on every run, FAIL included** — a FAIL that lives only in the chat is lost by the next `/clear`.

9. **Lint + write + commit.** Suggest that the user runs `REDOCLY_TELEMETRY=off pnpm dlx @redocly/cli lint docs/features/<slug>/contracts/openapi.yaml` (it downloads the tool; nothing is added to the repo). Its `info-license` warning is expected. Stage the files by name (everything in `docs/features/<slug>/contracts/`, and `.claude/rules/openapi.md` if step 2 wrote it) and propose the commit `10: API contract for <slug>` — **do not run `git commit`**: the user reviews the staged files first. Never push. Then **emit the stage-handoff block** per [`../_shared/handoff.md`](../_shared/handoff.md) — *What I did* (incl. the verdict and whether `.claude/rules/openapi.md` was added) + *Review* (`contracts/openapi.yaml`, `api-sync-report.md`, + `events.md` if the feature has integration events) + *Run next*: on `PASS` / `PASS (with deferrals)` → `/clear`, then `/sdlc:break-tasks <slug>`; on `FAIL` → the fix-the-source command the report names (`/create-prd`, `/sdlc:complete-sequence-diagrams` or `/design-data-model <slug>`), then `/design-api <slug> --reconcile`. A `FAIL` never hands off to `break-tasks`.

## Definition of Done

- `docs/features/<slug>/contracts/openapi.yaml` written: OpenAPI 3.1, `BearerAuth` global with public endpoints declaring explicit `security: []`, every error response a ProblemDetails, every operation with examples, all shared types via `$ref`.
- `api-sync-report.md` written alongside: `**Verdict:**` line first, field-origins table, the 5-point drift checklist (1–3 core, 4–5 supporting), with or without data model recorded, every core point ✓ or explicitly resolved, `unresolved_origins` empty (with data model) or listed (without), `Deferrals` listed with a next step (or "none").
- Verdict is `PASS` or `PASS (with deferrals)`. A `FAIL` report is a valid artifact but the stage is **not done** — the report names what to fix and the run is repeated with `--reconcile`.
- On the HTTP path, `.claude/rules/openapi.md` exists in the repo root (added from the baseline with the user's yes, or already there and read), or the report notes that the user declined it.
- The files are staged on `feature/<slug>-api-contract`, and the commit is proposed, not run.
- Every endpoint maps to a PRD §4 user story; every field traces to a `data-model.md` column (with data model) or has an explicit inferred origin noted (without); every error response uses a status and form the repo's handlers return.
- `contracts/events.md` present iff the feature publishes or handles integration events; each event has its fields, publisher, consumers and a failure note.

## Conflicts — human in the loop

| Conflict | Skill action |
|---|---|
| Field in `data-model.md` with no story in PRD covering it | Add it to the schema with a `# unused-in-prd` note in the report; ask the user. |
| A §6 sequence references a flow that maps to no endpoint | Flag `# orphan-sequence` in the report; ask (forgotten endpoint? internal job?). |
| PRD §5 constraint contradicts a `data-model.md` constraint | Take the stricter value; flag both; the human resolves which artifact is wrong. |
| Existing `openapi.yaml` has a field absent from every source | Keep it with a `# manual-addition` note; flag in the report. |
| A field disappeared from `data-model.md` | Keep it in the YAML with a `# stale` note; surface it — the human removes from the contract or restores in the model. |
| An existing endpoint would change in a way that breaks its clients | List what breaks and who calls it (search `src/frontend/apps/web/src`); ask: keep it compatible, or accept the break because nothing uses it yet. |
| An integration event's publisher or consumers differ from `docs/bc-map.md` | Flag both; the human decides which one is right. |

If 3 or more findings appear in one run, pause, list them, and ask whether to continue or fix the sources first.

## Anti-patterns

- **Contract written by hand**, then the model/sequences bent to fit it. The arrow is one-way: model + sequences + PRD → contract.
- **Skipping the drift check** because "it was just generated, of course it matches". Generation can match the PRD-as-read while diverging from the model or the sequences — different files, different authors. A clean 5/5 ✓ is cheap; a silent ✗ in production is not.
- **Writing `PASS` over an open finding.** A core ✗ that was not resolved with one of the four actions is a `FAIL`; a parked item without a `Deferrals` entry is a hidden deferral. The verdict is derived from the checklist, never typed from a feeling.
- **Writing `.claude/rules/openapi.md` without asking.** It changes every later session; add it only on the user's yes.
- **Committing the stage's output, or writing it on the previous stage's branch.** Work on `feature/<slug>-api-contract`; stage the files and propose the commit — the user reviews first.
- **Error responses from the PRD only.** PRD lists happy + a couple of errors; the §6 sequences hold the authorization and concurrent-state branches. Skipping them leaves blind spots.
- **Inventing a field** with no origin in any input, or **silently dropping** one that left `data-model.md` (keep it with a `# stale` note and surface it — the human decides).
- **Stack-specific schema or error names.** Schemas use the domain language from `data-model.md` (`Event`, `Attendee`) — not a C# or EF type name (`EventDto`), and no database error (`23505`) in an error text.
- **Errors that aren't ProblemDetails** (`{"error": "failed"}`), `/v1` or `?v=2` versioning, `nullable: true` (3.0 style — use `type: [string, null]`), or real PII in examples.
- **Re-deriving the contract form when `architecture-design` already declared it.** `target_surfaces` in `sad.md` is the primary signal — read it; the architecture-map derivation is the **fallback only** when the SAD/field is absent. Re-inferring HTTP-vs-events on every run can contradict what the SAD already decided.
- **Hiding that there is no data model yet.** A run without data model is a valid state, not a half-baked one. `unresolved_origins` must be visible. Pretending the contract is fully typed when it isn't sets the team up for silent drift when the model arrives.

## Sources of best practices

- **RFC 9457, Problem Details for HTTP APIs** — https://www.rfc-editor.org/rfc/rfc9457. The error shape and the `application/problem+json` media type.
- **Microsoft REST API Guidelines** — https://github.com/microsoft/api-guidelines. Resource-oriented paths, camelCase JSON names. Its error shape and versioning are not used here.
- **OpenAPI 3.1 specification** — https://spec.openapis.org/oas/v3.1.0. Full JSON Schema 2020-12 compatibility.

## References & templates

- `~/.claude/plugins/marketplaces/sdlc/plugin/skills/_shared/surfaces.md` (the `sdlc` plugin's) — the declared `target_surfaces` (read from `sad.md`) pick the contract form; this skill reads, never re-derives.
- [`../_shared/size-matrix.md`](../_shared/size-matrix.md) — how much to produce for each size: XS/S one resource, M and larger all of them.
- [`../_shared/handoff.md`](../_shared/handoff.md) — stage-handoff block format.
- [`./references/drift-check.md`](./references/drift-check.md) — report shape: verdict rules, field-origins table, 5-point drift checklist, deferrals, reconcile semantics.
- [`./templates/rules-openapi-baseline.md`](./templates/rules-openapi-baseline.md) — baseline `.claude/rules/openapi.md`, added at step 2 when missing and the user agrees (HTTP path).
- [`./templates/openapi.yaml`](./templates/openapi.yaml) — OpenAPI 3.1 scaffold: `BearerAuth`, page wrapper, ProblemDetails schemas.
- [`./templates/events.md`](./templates/events.md) — integration-event contract scaffold (publisher / consumers / fields / failure).

## Example invocation

> **User:** "api for events"
>
> **Skill behavior:**
> 1. `docs/features/events/PRD.md` exists → OK. `target_surfaces: [backend-service, web-frontend]` → OpenAPI, plus `events.md`; the web app only consumes the contract. `data-model.md` exists → a run with data model. `git switch -c feature/events-api-contract`.
> 2. `.claude/rules/openapi.md` is missing → shows the baseline and asks; the user says yes → written.
> 3. Copies `openapi.yaml` and `events.md` into `docs/features/events/contracts/`.
> 4. Existing slices: `GetEvents`, `GetEvent`, `CreateEvent`. `CreateEvent` keeps its request and gains the 409 for the event limit; `GetEvent` gains `date`, `location` and `version`; `GetEvents` also returns the event limit and the current count (AC-18). New: `UpdateEvent` (US-02) and `DeleteEvent` (US-05). `name` is 3–100 characters (PRD AC-02, model), `location` at most 200, `date` a day without a time (`format: date`); both can be null.
> 5. Errors from the §6 branches: invalid or already used name → 400 keyed `name`; no event for this id and owner → 404, also when it belongs to someone else; event limit reached on create → 409; an older `version` on update → 409; more than 10 edits in a minute → 429. No operation has two reasons for one status, so nothing to ask.
> 6. `events.md`: `EventDeleted(DeletedEventId)` → Attendees, Seating Plans, Seating Assistant; `EventLimitReached(AccountId)` → no consumer yet. Both match `docs/bc-map.md`. No `Idempotency-Key`: nothing asks for one.
> 7. Examples use placeholder data: `Test Event`, `Test Hall`.
> 8. Drift check: points 1–3 ✓. Point 4 ✓ — "not HTTP": AC-12, AC-14, AC-16 and AC-17 (web app only), AC-22 (`IEventAccess`). Point 5 ✓. One finding: `GetEvents` returns a plain list today and becomes an object, which breaks clients. The web app doesn't call it yet → the user picks Accept as is. Verdict: `PASS`.
> 9. Suggests the Redocly command, stages the contract files and the rules file, proposes the commit `10: API contract for events` without running it, and emits the stage-handoff block → next `/sdlc:break-tasks events`.
