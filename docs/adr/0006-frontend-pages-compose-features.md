---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-11-29"
stage: "00"
ticket: ""
---

# 0006 — Frontend features never import each other; pages in src/pages compose them

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** project owner

## Context

The SPA is organised by feature (`src/frontend/src/features/{feature}/`), mirroring the backend modules. The first screen that needed two contexts, the attendee list of an event, imported `fetchEvent` from `features/events/api` inside `features/attendees`. Product-wise that screen is really the **event details** page, and more sections will join it (tables, seating plan, assistant), each from a different context. Without a rule, every feature ends up importing every other one, which is the frontend version of the cross-module access that `AGENTS.md` § Architecture forbids on the backend.

## Decision drivers

- Feature folders should stay as independent as backend modules: a feature owns its API calls, types and components.
- Screens that combine contexts (event details) must not create feature-to-feature dependencies.
- A violation should fail lint, not wait for review. No extra packages.

## Considered options

1. **Pages compose features.** A `src/pages/` layer holds route-level screens. Pages may import any feature; features import only their own files.
2. **Public barrel per feature.** Features may import each other, but only through `features/{feature}/index.ts`.
3. **Shared layer.** Move data used by more than one feature (`fetchEvent`, `EventDetails`) to `src/shared/`.
4. **Duplicate per feature.** Each feature has its own copy of the calls and types it needs from another context.

## Decision outcome

**Chosen:** option 1. `EventDetailsPage` (`src/pages/EventDetailsPage.tsx`, route `/events/:eventId`) loads the event through `features/events/api` and hosts `AttendeesList` from `features/attendees`, which takes an `eventId` prop and knows nothing about events. "Event not found" is decided by the page, because the Attendees API answers an unknown event with an empty page. An ESLint `no-restricted-imports` rule on `src/features/**` forbids `../*` imports, so a feature cannot reach another feature or a page. `App.tsx` routes to pages and to single-feature screens (`EventsList`).

Option 2 keeps the coupling, just tidier. Option 3 turns `shared` into domain code and blurs which context owns the event data, which `AGENTS.md` forbids for the backend `Shared`. Option 4 makes types drift.

## Consequences

**Positive**
- Features depend only on their own backend context, and the import graph is checked by lint.
- Feature components take plain props (`eventId`), so their tests need no other context's API.
- New event sections (tables, seating) plug into the page without touching other features.

**Negative**
- One more folder, and the page holds the wiring (loading the event, not-found state).

**Neutral**
- The lint rule forbids any `../` import inside a feature, so features must stay flat (one folder each). Revisit the pattern if a feature gets subfolders, or when a `src/shared/` UI layer appears.

## Links

- `AGENTS.md` § Architecture; ADR-0002 (the same rule for backend modules); `.claude/rules/frontend.md`; `docs/architecture-map.md` § Frontend / UI foundation

## Update 2026-12-06

The SPA moved into a pnpm workspace: features are now in `src/frontend/apps/web/src/features/{feature}/`, pages in `src/frontend/apps/web/src/pages/`, and the rule in `apps/web/eslint.config.js` also blocks imports through the `@/` alias. The screens named above were removed with the old SPA and will be rebuilt there.
