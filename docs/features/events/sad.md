---
status: Draft
owner: "Mykhailo Smereka"
reviewers: ["Tech Lead", "Security Lead"]
updated_at: "2026-12-13"
feature_size: M
stage: "04-05"
ticket: ""
target_surfaces: [backend-service, web-frontend]  # §4 — read (never re-derived) by api-forge, complete-sequence-diagrams, break-tasks, plan-tests, review-feature
---

# Software Architecture Document — events

<!-- Stages 04-05 → see sdlc/plugin/skills/architecture-design/SKILL.md -->
<!-- 12 Arc42 sections. Empty sections — <!-- N/A: <one-line reason> -->. -->
<!-- C4 Context (L1) lives inline in §3. C4 Container (L2) lives inline in §5. -->
<!-- §6 Runtime view seeds the primary flow(s) here; complete-sequence-diagrams (stage 06) then -->
<!--    fills §6 with every critical flow / §5 AC — no cap. -->
<!-- Numbers in §10 come VERBATIM from PRD §6 NFR — no inventing, no rounding. -->

## 1. Introduction and goals

**Intent.** Turn the Events stub (id and name only) into a real, private parent for every other context. An **account** creates an event by giving only its name and becomes its **owner**; the date and venue are added once known. The owner sees their event list and each **event hub**, edits and deletes events, and is told about the **event limit** before trying to go over it. Events answers the other contexts' "may this account see or change this event" question (project [ADR-0007](../../adr/0007-event-access-verdict.md)) and announces every deletion so they remove their data. Built inside the existing Events module and the existing SPA; no new deployable (PRD §1, §2; committed approach: Name-First, Fill-In-Later).

**Top-3 quality goals (1-liners; full scenarios in §10):**

1. **Privacy of owned events** — an event that isn't yours, or was deleted, looks exactly like one that never existed, in Events' own slices and in the verdict other contexts get.
2. **Integrity under concurrency** — 0 accounts over the event limit and 0 owners with two events of the same name, even when requests race.
3. **Delete completeness** — other contexts' data for a deleted event is gone within 1 min in ≥ 99.9% of deletes.

Latency, time to interactive and accessibility (PRD §6) are further scenarios in §10, not deciding goals.

**Stakeholders.**

| Role | Interest | Sign-off owner? |
|---|---|---|
| account | Creates an event by name and lands where it can act (US-01, US-06, US-07) | No |
| owner | Edits, lists, opens and deletes its events; nobody else sees them (US-02–US-05, US-08) | No |
| Attendees, Seating Plans, Seating Assistant contexts | Consume the access verdict and `EventDeleted`; remove their data for a deleted event (AC-15, AC-22) | No |
| Security Lead | New ownership boundary and first personal data in Events (PRD §6.1: review required) | Yes (security review) |
| Tech Lead | SAD approval | Yes |
| PM (Mykhailo Smereka) | PRD owner; §10 quality goals, §11 risk severities | No |

<!-- Decision overrides (¶4) — filled by the Step-7 critic resolution loop; empty otherwise. -->

## 2. Constraints

Source: [`docs/architecture-map.md`](../../architecture-map.md) § Stack (reflects `197079b`; backend code unchanged since, frontend workspace already reflected).

**Technical.**
- C# on .NET 10, SDK `10.0.115` (`global.json`); .NET Aspire 13.6.5 orchestration.
- ASP.NET Core minimal APIs; EF Core 10 via `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5; OpenTelemetry 1.17 through `ServiceDefaults`.
- PostgreSQL 18.3, one schema per module (`events` for this feature).
- SPA: React 19.3, TypeScript 6.0, Vite 8, Tailwind CSS 4 in the pnpm 11 + Turborepo 2 workspace `src/frontend`; components from `@workspace/ui` (shadcn/ui, style `base-nova` on Base UI, `lucide-react`). No router and no server-state library yet.
- Tests: xUnit v3 + Shouldly + Testcontainers.PostgreSql (real PostgreSQL); Vitest + React Testing Library + jsdom.
- Architecture: modular monolith with vertical slices (project ADR-0001, ADR-0002); in-process integration events (ADR-0003); schema per module, UUIDv7, DB unique index per uniqueness rule (ADR-0004); caller from `ICurrentAccount` (ADR-0005); frontend features never import each other (ADR-0006); access verdict for other contexts (ADR-0007); limits enforced in the owning context under an advisory lock (ADR-0008).

**Organisational.**
- One developer, inside the ~2-month MVP (`SPEC.md`); no hard deadline. Events goes first because Attendees, Seating Plans and the Seating Assistant build on an owned event (PRD §1).
- **Release:** Development only until Accounts brings JWT sign-in (ADR-0005). Outside Development there is no authentication scheme, so owners and privacy can't hold there; see §11.

**Conventions.**
- [`AGENTS.md`](../../../AGENTS.md), [`ARCHITECTURE.md`](../../../ARCHITECTURE.md), `.claude/rules/backend-modules.md`, `events.md`, `frontend.md`, `backend-tests.md`.
- Feature slices `Features/{Feature}/{Feature}.cs` with `internal HandleAsync` → `TypedResults`; errors as ProblemDetails; additive-only API changes under `/api`.
- Ids `Guid.CreateVersion7()`; UTC `timestamptz`; the event date is `DateOnly` (`date` column, no time zone).
- Dependencies: permissive licenses only (`AGENTS.md` § Dependencies), `node tools/check-licenses.mjs` after any package change, lock files committed.

**Regulatory / external.**
- Event name and venue are **confidential** personal data: they may contain people's names and a home address (PRD §6.1). No specific regulation is named in the PRD.
- Security review required before release (PRD §6.1).
- Share links remain the only anonymous endpoints (ADR-0005); every Events endpoint requires a signed-in account.

## 3. Context and scope

SeatingPlanner lets an account plan seating for its occasions; the Events context holds the occasion itself: its owner, name, optional date and venue, and the limit on how many an account may hold. This feature draws the trust boundary around the **owner**: only the account that created an event can reach it, through the SPA or through any other context, and every other context depends on Events' answer instead of applying the owner rule itself (project ADR-0007). Deleting an event crosses the boundary the other way: Events announces it and each context removes its own data.

**External systems (in / out):**

| Actor or system | Type | Interaction |
|---|---|---|
| account / owner | Person | Creates, lists, opens, edits and deletes its events in the SPA (one person; "owner" is the account in relation to an event it created) |
| Attendees context | System (internal, exists) | Will ask Events for the access verdict before reading or changing an event's attendee list; will consume `EventDeleted`. Neither is wired in this feature (PRD §6.1 known gap) |
| Seating Plans context | System (internal, planned) | Same verdict + `EventDeleted`; its share links stop showing a deleted event's plan (AC-15) |
| Seating Assistant context | System (internal, planned) | Same verdict + `EventDeleted` |
| Subscriptions context | System (internal, planned) | Will own the event limit; until it exists the limit is fixed at 1 inside Events (PRD §1 override, §4) |
| Amazon Cognito | System (external, planned) | Will sign the account in (JWT, ADR-0005); in Development a fixed account is signed in instead |

Trust boundary: the Server trusts only the account from `ICurrentAccount`; event ids, names and venues from the client are untrusted input (owner never taken from the request; name and venue always rendered as plain text).

**C4 Context (L1):**

```mermaid
C4Context
    title Events feature — System Context

    Person(account, "Account (owner of its events)", "Creates an event by name, fills in date and venue later, edits, lists and deletes its events")

    System(events, "SeatingPlanner — Events", "Owned events, event limit, access verdict for other contexts, deletion announcements")
    System(attendees, "Attendees context", "Attendee list per event; exists, not yet gated by the verdict")
    System(seating, "Seating Plans context", "Planned: seating plans and share links per event")
    System(assistant, "Seating Assistant context", "Planned: seating suggestions per event")
    System(subscriptions, "Subscriptions context", "Planned: owns tier limits; not used yet")
    System_Ext(cognito, "Amazon Cognito", "Planned sign-in and JWTs; Development signs in a fixed account")

    Rel(account, events, "Creates, views, edits, deletes events", "HTTPS, SPA")
    Rel(account, cognito, "Signs in (later)", "Hosted UI, PKCE")
    Rel(attendees, events, "Asks may this account see or change this event", "in-process contract")
    Rel(seating, events, "Asks the access verdict", "in-process contract")
    Rel(assistant, events, "Asks the access verdict", "in-process contract")
    Rel(events, attendees, "Announces EventDeleted", "integration event")
    Rel(events, seating, "Announces EventDeleted", "integration event")
    Rel(events, assistant, "Announces EventDeleted", "integration event")
    Rel(events, subscriptions, "Will read the event limit (later)", "in-process contract")
```

## 4. Solution strategy

**Target surface(s) (the first decision — what's being built):** `[backend-service, web-frontend]`

- `backend-service` — the Events module's API under `/api/events` in the existing Server, plus its in-process contract for other contexts (`SeatingPlanner.Modules.Events.Contracts`). A mobile app later uses the same API (project ADR-0001).
- `web-frontend` — screens in the existing SPA `webfrontend`, built from `@workspace/ui` (shadcn/ui, `base-nova`) components and the theme tokens in `packages/ui/src/styles/globals.css`; new primitives are added with `pnpm dlx shadcn@latest add`, never hand-rolled.
- Inline (no ADR): both containers already exist and project ADR-0001 fixed "monolith + React SPA, mobile reuses the API".

Feature ADRs live in `docs/features/events/adr/` and continue the project's numbering (0009+), so an ADR number is never ambiguous.

**Top strategic choices (the seeds for ADRs):**

1. **UI architecture: SPA routed with React Router, server data through TanStack Query** — the first multi-screen feature sets the pattern: routes `/` (landing), `/events`, `/events/new`, `/events/:eventId`; feature-owned query and mutation hooks over the `api.ts` wrappers; a mutation invalidates the list and hub queries so they show the latest details (AC-04, AC-05, AC-08, AC-13). The SPA itself is ADR-0001. → [ADR-0009](adr/0009-react-router-and-tanstack-query-in-the-spa.md)
2. **Event limit fixed at 1 inside Events, enforced under an advisory lock** — one internal `IEventLimit` returns 1; `CreateEvent` locks on the owner, counts and inserts in one transaction, so a double click or two tabs can't go over the limit (QG-2; AC-19, AC-20). The list response carries the limit and count for AC-18. Amends project ADR-0008 and closes PRD §8 OQ #2. → [ADR-0010](adr/0010-fixed-event-limit-in-events-under-advisory-lock.md)
3. **Ownership enforced in every query, one access verdict for other contexts** — every Events slice loads by id **and** owner (`ICurrentAccount`), so not-yours, deleted and never-existed are the same "not found" (QG-1; AC-21). Other contexts get the same check through `IEventAccess` in `Events.Contracts` (project ADR-0007, implemented in this feature for AC-22). No new ADR: ADR-0005 and ADR-0007 already decide it.
4. **Delete: hard delete, then `EventDeleted` over the in-memory channel; the outbox is a release gate** — Events deletes the row and publishes `EventDeleted(EventId)` after the commit (project ADR-0003). While nothing runs in production, losing an in-flight `EventDeleted` on a crash, or a failing handler that isn't retried, is accepted; the PostgreSQL outbox planned in ADR-0003 must exist before the first production release, because QG-3 (≥ 99.9% within 1 min) and AC-12's "deleted for good" depend on it (§11). No orphan-sweep query. Closes PRD §8 OQ #1. Inline: ADR-0003 already holds the decision; only the release gate is new.

Each tactical decision in later sections should be traceable to one of these strategic seeds. Tactical decisions that *contradict* a strategic choice are red flags — surface them in §11 Risks.

## 5. Building block view

<!-- 🎯 Навіщо: ВНУТРІШНЯ ДЕКОМПОЗИЦІЯ — модулі, контейнери, БД. Статична топологія:   -->
<!--           хто з ким може говорити. Без §5 §6 (сценарії) не має словника учасників. -->
<!-- 📋 Що писати: 1 абзац про стиль (шари/гексагональна/clean/на подіях) +            -->
<!--           дерево папок + Mermaid C4Container.                                       -->
<!-- 📌 ОДИН Container на кожну оголошену target_surface (frontmatter): fullstack        -->
<!--           [backend-service, web-frontend] = backend-API container + web/SPA container; -->
<!--           [backend-service, mobile-app] = API + mobile app. Container(web, …) нижче — -->
<!--           лише приклад однієї поверхні; додай/заміни під оголошене у §4. → _shared/surfaces.md -->
<!-- 📌 Приклад: «web-app, content-api, media-worker, postgres, s3, cdn».                -->

<One paragraph: layered / hexagonal / clean / event-driven. Why.>

**Internal decomposition:**

```
<e.g. internal/modules/goals/>
├── domain/       <entities + sentinel errors>
├── app/          <use cases / services>
├── infra/        <repository + outbox impl>
├── ports/        <HTTP handlers, DTOs, error mapping>
└── module.go     <self-wiring>
```

**C4 Container (L2):**

```mermaid
C4Container
    title <system> — Containers

    Person(user, "<User>")

    Container_Boundary(boundary, "<Our System>") {
        Container(web, "<Web/API container>", "<technology>", "<purpose>")
        Container(svc, "<Service container>", "<technology>", "<purpose>")
        ContainerDb(db, "<DB>", "<technology>", "<purpose>")
    }

    System_Ext(ext, "<External>", "<purpose>")

    Rel(user, web, "<interaction>", "<protocol>")
    Rel(web, svc, "<service calls>")
    Rel(svc, db, "<reads/writes>", "<driver>")
    Rel(svc, ext, "<emits>", "<protocol>")
```

## 6. Runtime view

<!-- 🎯 Навіщо: ПОТІК У RUNTIME для 1-2 критичних сценаріїв. Хто з ким коли і у якому     -->
<!--           порядку говорить. Без §6 §5 — лише купа коробок без життя.                  -->
<!-- 📋 Що писати: Mermaid sequenceDiagram. Учасники — імена з §5 (не вигадуй нові!).      -->
<!--           Повідомлення семантичні («складає чорновик»), БЕЗ HTTP-методів/шляхів —     -->
<!--           ендпоінт-рівневі sequence-діаграми зʼявляться у stage 06 (api-forge).        -->
<!-- ⏳ RESERVED FOR SEQUENCES: architecture-design сіє лише primary flow(s) тут.          -->
<!--           complete-sequence-diagrams (stage 06) ДОПОВНЮЄ §6 кожним критичним flow /    -->
<!--           кожним §5 AC — без обмеження. Не намагайся покрити все тут.                  -->
<!-- 📌 Приклад: «methodist → web-app: складає чорновик → web-app → content-api: зберегти». -->

**Critical flow 1: <flow name>**

```mermaid
sequenceDiagram
    actor User
    participant API
    participant Service
    participant DB
    User->>API: <request>
    API->>Service: <call>
    Service->>DB: <write tx>
    DB-->>Service: ok
    Service-->>API: result
    API-->>User: 201
```

<!-- For XS/S: 1 flow above is enough. For M+: add 2-4 more (e.g. failure-mode flow, async flow). -->

**Critical flow 2: <e.g. async event propagation>** — <if applicable, otherwise N/A>.

## 7. Deployment view

<!-- 🎯 Навіщо: ТОПОЛОГІЯ, яку DevOps має знати без читання Helm-чартів — скільки реплік,  -->
<!--           де живе фоновий обробник, ПРИ ЯКИХ ЧИСЛАХ масштабуємось.                     -->
<!-- 📋 Що писати: 2-3 речення про топологію + метрики + алерти + конкретні числа-пороги.   -->
<!-- 📌 Приклад: «500 IC → партиціонування за кварталом» (не «при зростанні подумаємо»).    -->
<!-- 🎯 Можна N/A для XS/S функцій, що переюзають існуюче розгортання без змін.            -->

<Topology in 2-3 sentences. Where it runs (k8s / VM / serverless), replicas, scaling thresholds.>

**Monitoring:**
- <Metrics — e.g. Prometheus `<metric_name>`>
- <Alerts — e.g. "outbox lag > 10 min → page on-call">
- <Tracing — e.g. OpenTelemetry HTTP spans>

**Scaling thresholds:**
- <e.g. 500 IC × 5 goals × 26 checkpoints/Q = 65k rows/year — comfortable in one table>
- <e.g. partitioning by quarter at >500k rows/year>

<!-- For XS/S that doesn't change deployment: <!-- N/A: feature reuses existing deployment unit -->. -->

## 8. Crosscutting concepts

<!-- 🎯 Навіщо: НАСКРІЗНІ ПАТЕРНИ, які перетинають кілька модулів: логування, помилки,    -->
<!--           авторизація, ID strategy, outbox, кеш. ⭐ Друга найгустіша секція.          -->
<!--           Якщо патерн всередині одного модуля — він НЕ сюди. Якщо це конвенція        -->
<!--           проєкту в цілому — у CLAUDE.md.                                              -->
<!-- 📋 Що писати: таблиця концепт / конвенція / де визначено. Один рядок на концепт.      -->
<!-- 📌 Приклад: «UUID v7 (час+випадковий, сортується) у app-layer» — як default з CLAUDE.md. -->

| Concept | Convention | Where defined |
|---|---|---|
| Logging | <e.g. structured slog, fields `module=<name>`> | <CLAUDE.md §X or here> |
| Authentication | <e.g. JWT via session middleware> | <CLAUDE.md §X> |
| Error handling | <e.g. domain sentinel → ports/errors.go → apperr JSON> | <CLAUDE.md §X> |
| ID strategy | <e.g. UUID v7 in app layer> | <CLAUDE.md §X> |
| Internationalisation | <e.g. N/A, English only> | — |
| Observability | <e.g. OpenTelemetry on HTTP boundaries> | — |
| Outbox / events | <module-specific patterns, if any> | <here> |

## 9. Architecture decisions

<!-- 🎯 Навіщо: ЗВОРОТНИЙ ІНДЕКС на папку adr/. `ls adr/` дає файли, §9 дає семантику —    -->
<!--           чому вони існують, до якого зрізу SAD привʼязані, у якому статусі.           -->
<!-- 📋 Що писати: таблиця з 4 колонками. Один рядок на ADR. Mixed status — це OK.         -->
<!-- 📌 Приклад: «0001 | Зберігати урок як таблицю блоків | Accepted | §4».                -->

| # | Title | Status | Section |
|---|---|---|---|
| <NNNN> | <imperative — e.g. "Use sliding window for rate limiting"> | Accepted | §<N> |
| <NNNN> | <imperative — e.g. "Co-locate outbox worker in API process"> | Accepted | §<N> |

ADR files live under `docs/features/<slug>/adr/NNNN-<title>.md`.

## 10. Quality requirements

<!-- 🎯 Навіщо: ДЕРЕВО ЯКОСТЕЙ (Quality Tree) — беремо мету з §1 і розкладаємо на          -->
<!--           конкретні листя: тести, метрики, конфіги, drill-и. ⭐ Без §10 §1 — це       -->
<!--           маніфест. З §10 кожна декларація мапиться на щось, ЩО МОЖНА ДОВЕСТИ.        -->
<!-- 📋 Що писати: на кожну якість з §1 — When / Then / How verify. Числа з PRD §6 NFR     -->
<!--           ДОСЛІВНО (не округлюй p95 ≤250мс до ≤300мс — це F6-помилка критика).        -->
<!-- 📌 Приклад: «p95 ≤500 мс на UPDATE блоку, перевіримо k6 load test 100 req/s».        -->

Each top-3 goal from §1 expanded into a full scenario:

**QG-1. <quality attribute>**
- **When:** <trigger condition>
- **Then:** <expected behavior with numbers from PRD NFR>
- **How verify:** <test / chaos drill / load test / observability>

**QG-2. <quality attribute>**
- **When:** <trigger>
- **Then:** <expected>
- **How verify:** <how>

**QG-3. <quality attribute>**
- **When:** <trigger>
- **Then:** <expected>
- **How verify:** <how>

## 11. Risks and technical debt

<!-- 🎯 Навіщо: ⭐ збирає ВСЕ, що може зламатись — і не лише технічне. Без §11 ризики   -->
<!--           обговорюються на стендапах і губляться; борг лишається у голові того,    -->
<!--           хто його прийняв.                                                          -->
<!-- 📋 Що писати: таблиця ризик/борг — серйозність — мітигація — власник. Технічний    -->
<!--           борг окремою секцією.                                                      -->
<!-- 📌 Приклад: «EM не пушить — member не оновлює дані | High | …». Перший ризик —      -->
<!--           часто продуктовий, не технічний. Це нормально.                            -->

<!-- Severity column literals: Low / Medium / High for regular risks; "Open question" for rows
     created by Step-7 `Save as Open Question` resolutions (see references/socratic-loop.md). -->

| Risk / debt | Severity | Mitigation | Owner |
|---|---|---|---|
| <e.g. Outbox lag may reach hours during downstream outage> | Medium | <Alert >10 min, on-call playbook, retry backoff> | <DevOps> |
| <e.g. No event schema versioning in v1> | Medium | <ADR-NNNN planned for v2, graceful handling of unknown fields> | <Backend> |
| Open architectural decision: <decision-headline> | Open question | Resolve before <stage trigger or YYYY-MM-DD>; <inline rationale from Step-7 Save-as-OQ> | <owner> |

**Accepted debt (acceptable in v1, plan to fix later):**
- <e.g. Goal entity is not versioned (immutable) — OK for v1, may need audit versioning in v2>

## 12. Glossary

<!-- 🎯 Навіщо: ⭐ СЛОВНИК ДОМЕНУ, який припиняє суперечки через рік («checkpoint —      -->
<!--           weekly чи biweekly? Quarter — календарний чи фіскальний?»).                -->
<!-- 📋 Що писати: таблиця термін / значення. Бізнес-терміни + технічні вперемішку.       -->
<!--           Один термін може мати дві мови у заголовку: «Goal (Обʼєктив)».              -->
<!-- 📌 Приклад: «Lesson | урок усередині курсу, що складається з блоків (text, video)». -->

| Term | Meaning |
|---|---|
| <e.g. Goal> | <quarterly intent in statement form> |
| <e.g. KR> | <Key Result — measurable target linked to a Goal> |
| <e.g. Checkpoint> | <bi-weekly progress update on a KR> |
