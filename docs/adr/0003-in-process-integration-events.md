---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-11-29"
stage: "00"
ticket: ""
---

# 0003 — Deliver integration events in process through a Channel, with an outbox later

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** project owner (map-architecture foundation session)

## Context

`docs/bc-map.md` defines the integration events between contexts (for example `EventDeleted` → Attendees, Seating Plans, Seating Assistant) and chooses an in-memory `Channel<T>` first, then a PostgreSQL outbox. Nothing is in code yet. MediatR and MassTransit v9+ are excluded by license.

## Decision drivers

- No commercial or copyleft packages (`AGENTS.md` § Dependencies).
- MVP in about two months: the smallest thing that works.
- Moving to an outbox must not change any handler.

## Considered options

1. **Hand-written bus in `Shared`, dispatcher in the Server** — `Channel<T>` in process, outbox later.
2. **Dispatcher in a separate worker host** — needs a durable queue between hosts from day one, so the outbox comes first.
3. **A third-party bus** (MassTransit v8, Wolverine, ...) — more features, but license and upgrade risk, and more than the MVP needs.

## Decision outcome

**Chosen:** option 1.
- `SeatingPlanner.Shared` gets the transport: `IIntegrationEvent` (with `EventId` (UUIDv7) and `OccurredOn` (UTC)), `IIntegrationEventHandler<TEvent>`, `IEventPublisher`, and the `Channel`-backed implementation with a `BackgroundService` dispatcher.
- Event records live in the publisher's `Contracts` project (ADR-0002). Handlers live in the consuming module and are registered in `Add{Name}Module`.
- A slice publishes only after its own `SaveChanges` succeeds. The dispatcher runs each handler in its own DI scope, logs and traces failures, and never stops on one failing handler.
- Handlers are idempotent (running one twice has the same result as once), so the later outbox can deliver at least once.
- The Server hosts the dispatcher. The MigrationService does not register handlers.

## Consequences

**Positive**
- No dependency. Small and easy to test (tests call handlers directly, plus one dispatcher test).
- The outbox replaces only the publisher and dispatcher.

**Negative**
- Events still in the channel are lost if the process stops (accepted risk in `docs/bc-map.md`), for example an attendee who stays seated after removal. The outbox fixes this.
- No retry in the MVP: a failed handler is logged only.

**Neutral**
- Integration events are not domain events. Inside a module, related changes happen in one transaction, not through the bus.

## Links

- `docs/bc-map.md` § How the contexts talk, § Context map; ADR-0002
