---
paths:
  - "src/frontend/**"
---
# Frontend conventions
- Feature folders under `src/frontend/src/features/{feature}/`: `api.ts` (typed `fetch` wrappers taking an `AbortSignal`, throwing on `!response.ok`), `{Component}.tsx`, co-located `{Component}.css`. A feature imports only its own files, never another feature or a page (lint-enforced). Screens that combine features live in `src/frontend/src/pages/` (`EventDetailsPage`) and pass plain props such as `eventId` to feature components (ADR-0006). `App.tsx` only routes to pages and features.
- Call the backend with relative `/api/...` URLs (Vite proxies to the Server). Handle loading/error/empty states and abort in-flight fetches in `useEffect` cleanup.
- Routing: `react-router`, with routes composed in `App.tsx`. Keep shareable view state (page, sort) in the URL query string (`useSearchParams`), not in component state.
- Tests: co-located `{Component}.test.tsx` (Vitest + React Testing Library, `@testing-library/jest-dom` matchers via `src/test/setup.ts`). Stub `fetch` with `vi.stubGlobal`, and wrap routed components in a `MemoryRouter`. Every new or changed component ships with tests for its loading, error and empty states and its interactions.
- Reuse the global classes/tokens in `App.css`/`index.css` (`card`, `section-header`, `refresh-button`, `error-message`, `loading-skeleton`, `visually-hidden`, `--item-bg` etc.) before adding new ones.
