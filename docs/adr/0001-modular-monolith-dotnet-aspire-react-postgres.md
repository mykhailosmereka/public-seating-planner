---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-11-29"
stage: "00"
ticket: ""
---

# 0001 — Build one modular monolith on .NET 10, Aspire, React and PostgreSQL

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** project owner (map-architecture foundation session)

## Context

The stack is already in code and in `AGENTS.md` § Stack. This ADR records why, so it is not reopened per feature. The MVP target is about two months; a mobile app is planned after the MVP.

## Decision drivers

- One developer, about two months to an MVP: one deployable, one database, local run with one command.
- Six bounded contexts (`docs/bc-map.md`) that must stay independent enough to split later.
- Permissive licenses only (`AGENTS.md` § Dependencies).
- A future mobile client must use the same API as the SPA.

## Considered options

1. **Modular monolith** — one process, one PostgreSQL database, one module per bounded context.
2. **Microservices per context** — a service and a database per context, talking over the network.
3. **Unstructured monolith** — one project, layered by technical concern.

## Decision outcome

**Chosen:** option 1, with .NET 10 (LTS) + Aspire for orchestration, a React + Vite SPA, PostgreSQL. Module boundaries give most of the independence of option 2 without the operational cost; option 3 would let contexts leak into each other.

## Consequences

**Positive**
- One build, one deploy, in-process calls, no distributed transactions.
- Aspire gives local orchestration, telemetry and health checks.

**Negative**
- Boundaries are kept by convention and tests, not by the network (see ADR-0002).
- All modules scale together.

**Neutral**
- A module can later move into its own service: its contracts and events (ADR-0002, ADR-0003) become the network API.
- The mobile app is one more client of the HTTP API.

## Links

- `AGENTS.md` § Stack, § Architecture; `docs/bc-map.md`; `docs/architecture-map.md`
