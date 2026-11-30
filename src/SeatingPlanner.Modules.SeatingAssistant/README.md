# Seating Assistant (Core context)

Not built yet: this folder holds only this README until the module is created.

## Why this context
Proposing a seating automatically. A suggestion has its own lifecycle (requested, generated or failed, then accepted, rejected or discarded) and its own logic: a deterministic solver, plus AI that turns free-text wishes into weights, paid with AI credits.

## Vocabulary
- **Suggestion**: a proposed seating for a whole plan; one open suggestion per plan.
- **Seating wishes**: optional free text, interpreted by AI into weights.
- **Solver**: hand-written heuristic: strict constraints first, then groups, then local search.
- **Accept / Reject / Discard**: accept replaces the plan's seating; a stale suggestion is discarded.

## Publishes
- `SuggestionAccepted` (plan and assignments)

## Listens to
- `SeatingPlanDeleted`
- `EventDeleted`

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
