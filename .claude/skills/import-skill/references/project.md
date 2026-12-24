# SeatingPlanner — facts for adapting skills

Short reference for import-skill. When in doubt, the source files below win over this summary; re-read them if a step depends on a detail.

## Product and domain

SeatingPlanner helps organisers plan who sits where at an event (weddings, dinners, conferences). Sources: `README.md`, `SPEC.md` (goals, non-goals, Free tier limits, acceptance criteria), `docs/bc-map.md` (bounded contexts, vocabulary, integration events, glossary).

Bounded contexts (one backend module each): Accounts, Subscriptions, Events, Attendees, Seating Plans, Seating Assistant.

Vocabulary to use in examples (see `docs/bc-map.md` "Contexts at a glance" and "Glossary"): Event, Owner, Attendee, Attendee list, Group, Couple, Rule, Seating plan, Table, Seat, Assignment, Broken rule, Share link, Suggestion, Seating wishes, Tier, Limit, AI credit.

Good example scenarios: printable/location handouts, seating constraints (keep a couple together, keep two people apart), importing an attendee list, AI seating suggestions with credits, last-minute changes on the event day, large events (500 attendees) vs small dinners.

## Stack (for tech-term lists and examples)

- Backend: .NET 10, ASP.NET Core, .NET Aspire, EF Core, PostgreSQL (Npgsql), modular monolith with vertical slices.
- Frontend: React + Vite + TypeScript, pnpm/Turborepo, shadcn/ui (Base UI), Tailwind CSS 4.
- Planned: AWS, Anthropic Claude API, Amazon Cognito (sign-in).
- Not used here (typical leftovers from other projects): Redis, Kafka, MySQL, SQLAlchemy, gorm, nginx, Django, Spring.

## Where things live (for scan paths)

- Backend modules: `src/SeatingPlanner.Modules.{Name}/Features/`, public contract in `src/SeatingPlanner.Modules.{Name}.Contracts/`.
- Frontend screens: `src/frontend/apps/web/src/features/{feature}/`, multi-feature pages in `src/frontend/apps/web/src/pages/`, shared UI in `src/frontend/packages/ui`.
- Docs: `docs/bc-map.md`, `docs/architecture-map.md` (module inventory, tech debt), `docs/adr/` (`0001`–`0008`), `docs/features/{slug}/` (per-feature artifacts), `docs/next-steps.md`.
- Conventions: `AGENTS.md`, `ARCHITECTURE.md`, `.claude/rules/*.md`.
- Skills: project skills in `.claude/skills/`; the `sdlc:*` plugin skills (write-prd, architecture-design, fix-term, …) are installed and may be referenced.

## Rules that affect skills

- English everywhere.
- Never commit or push without explicit approval; no commits on `main` or `release/*`; branches `feature/…`, `bugfix/…`, `chore/…`.
- Only permissive licenses for dependencies (see `AGENTS.md` § Dependencies) — relevant if a skill suggests adding packages.
- Decisions the user made in earlier imports — keep unless asked:
  - the `01: idea-brief for <slug>` style commit messages inside skills stay (they will match user-story numbering);
  - per-feature glossaries (`CONTEXT.md`) are planned; don't redirect glossary steps to `docs/bc-map.md`.
