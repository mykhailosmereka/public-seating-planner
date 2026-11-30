---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-11-29"
stage: "00"
ticket: ""
---

# 0002 — Expose each module only through a SeatingPlanner.Modules.{Name}.Contracts project

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** project owner (map-architecture foundation session)

## Context

`docs/bc-map.md` says a context never reads another context's tables and uses only its public contract: query interfaces and integration events. No contract exists in code yet. Seating Plans and Seating Assistant need queries on Attendees and Events, and the first `EventDeleted` handler is close.

## Decision drivers

- Modules must not reach into each other's internals (`AGENTS.md` § Architecture).
- A violation must fail the build, not wait for review.
- No extra packages where a small hand-written check does.

## Considered options

1. **A `Contracts` project per module** — public query interfaces, DTOs and integration-event records; other modules reference only that project.
2. **All contracts in `SeatingPlanner.Shared`** — one project for every module's interfaces and events.
3. **Public types inside the module project** — consumers reference the whole module.

## Decision outcome

**Chosen:** option 1. `SeatingPlanner.Modules.{Name}.Contracts` holds only public interfaces, records and enums: no EF, no ASP.NET, no logic. The module implements the interfaces internally and registers them in `Add{Name}Module`. A module project may reference `Shared` and other modules' `*.Contracts`, never another module project. A reflection-based architecture test (no extra package) checks the project references and fails on a violation. Option 2 turns `Shared` into domain code, which `AGENTS.md` forbids. Option 3 exposes the internals.

## Consequences

**Positive**
- Dependencies between contexts are visible in the `.csproj` files and tested.
- Contracts stay small and stable. A module's internals can change freely.

**Negative**
- One more project per module (12 for 6 contexts), each with its own lock file.

**Neutral**
- `{Name}Module.cs` stays the only public type in the module project itself.

## Links

- `docs/bc-map.md` § How the contexts talk; ADR-0003; `.claude/rules/backend-modules.md`
