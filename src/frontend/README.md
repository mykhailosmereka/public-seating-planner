# Seating Planner frontend

pnpm workspace (Turborepo) with a Vite + React SPA and a shadcn/ui component package.

- `apps/web` — the SPA (Aspire resource `webfrontend`). Feature code in
  `src/features/{feature}`, route-level screens in `src/pages` (ADR-0006).
- `packages/ui` (`@workspace/ui`) — shadcn/ui components (Base UI, Tailwind CSS 4),
  theme tokens in `src/styles/globals.css`.

## Commands (run here, in `src/frontend`)

```bash
pnpm install          # once, and after every dependency change
pnpm dev              # every package's dev task (Aspire runs apps/web on its own)
pnpm test             # Vitest + React Testing Library
pnpm lint             # ESLint in every package
pnpm typecheck        # tsc -b
pnpm build            # tsc -b && vite build
pnpm format           # Prettier (write); pnpm format:check to verify
```

## Adding components

```bash
pnpm dlx shadcn@latest add button -c apps/web
```

This places the components in `packages/ui/src/components`. Import them from the `ui` package:

```tsx
import { Button } from "@workspace/ui/components/button"
```
