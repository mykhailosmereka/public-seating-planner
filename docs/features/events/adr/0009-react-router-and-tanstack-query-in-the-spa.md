---
status: Accepted
owner: "Mykhailo Smereka"
reviewers: []
updated_at: "2026-12-13"
feature_size: M
stage: "04-05"
ticket: ""
---

# 0009 — Route the SPA with React Router and load server data with TanStack Query

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** Mykhailo Smereka (architecture-design walk for `events`)

## Context

The SPA (`src/frontend/apps/web`) is one placeholder page with no router and no server-state library (`docs/architecture-map.md` § Frontend / UI foundation). Events is the first feature with several screens: landing that sends an account to create or to its list (PRD AC-16/17), the event list, create, and the event hub, plus edit and delete that must leave every screen showing fresh data (AC-04, AC-05, AC-08, AC-13). `.claude/rules/frontend.md` says the first multi-screen feature adds `react-router`; the map lists the server-cache library as "deferred to the first feature that needs it". Both choices become the pattern every later screen follows (Attendees, Seating Plans).

## Decision drivers

- Time to interactive for the create screen ≤ 2 s on a mid-range phone over 4G (PRD §6 NFR).
- After an edit or delete, the list and hub show the latest details (AC-04, AC-05, AC-08, AC-13).
- Permissive licenses only (`AGENTS.md` § Dependencies); `.claude/rules/frontend.md` names `react-router`.
- Seating Plans (drag and drop, frequent small writes) will need cached server state and refetch-after-change anyway.

## Considered options

1. **React Router + plain per-feature `fetch` wrappers** — declarative routes in `App.tsx`; each screen loads on open with `useEffect` + `AbortController`; no cache; a cache library deferred to Seating Plans.
2. **React Router + TanStack Query** — same routes; server data read and written through TanStack Query (cached responses, request de-duplication, refetch after a change through cache invalidation).
3. **TanStack Router + TanStack Query** — type-checked route and search params instead of React Router; against the router named in `frontend.md`.

## Decision outcome

**Chosen:** option 2. It sets the server-state pattern now, on a small feature, instead of retrofitting it when Seating Plans needs it; invalidating the list and hub queries after a mutation meets the fresh-data criteria without hand-written reload logic, and React Router stays the router `frontend.md` already names.

- `react-router` (MIT), declarative mode, routes composed in `App.tsx`: `/` (landing: reads the event list, then goes to `/events/new` when empty, else `/events`), `/events`, `/events/new`, `/events/:eventId` (hub). Shareable view state stays in the URL.
- `@tanstack/react-query` (MIT): one `QueryClient` + `QueryClientProvider` in `main.tsx`. Each feature keeps its typed `fetch` wrappers in `api.ts` (taking an `AbortSignal`, throwing on `!response.ok`) and wraps them in its own query and mutation hooks; query keys are owned by the feature (`["events"]`, `["events", eventId]`). A mutation invalidates the keys it changes.
- Features still never import each other (ADR-0006); pages compose them and pass plain props such as `eventId`.

## Consequences

**Positive**
- Back-navigation to the list or hub shows cached data at once, then refreshes it.
- One pattern for loading, error and refetch-after-change that Attendees and Seating Plans reuse.

**Negative**
- Two new runtime dependencies (check licenses with `node tools/check-licenses.mjs`; both MIT at the time of writing) add to the bundle that the 2 s time-to-interactive target has to absorb.
- `.claude/rules/frontend.md` must be updated: data loading goes through TanStack Query hooks over the `api.ts` wrappers, and component tests wrap the tree in a fresh `QueryClient` (retries off).

**Neutral**
- Moving to TanStack Router later changes only route declarations, not data loading.

## Links

- PRD: [[../PRD.md]] (AC-04, AC-05, AC-08, AC-13, AC-16, AC-17; §6 NFR time to interactive)
- SAD: [[../sad.md]] §4
- Related ADR: project [ADR-0001](../../../adr/0001-modular-monolith-dotnet-aspire-react-postgres.md) (SPA), [ADR-0006](../../../adr/0006-frontend-pages-compose-features.md) (pages compose features)
