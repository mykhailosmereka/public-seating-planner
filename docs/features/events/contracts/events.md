---
status: Draft
owner: "Mykhailo Smereka"
reviewers: []
updated_at: "2026-12-24"
feature_size: M
---

# Events — integration events

Integration events ([ADR-0003](../../../adr/0003-in-process-integration-events.md)) the Events module publishes in this feature. It handles none: `AccountDeleted` arrives with the Accounts context (PRD §3).

## Channel: in-process

- **Publisher:** `Events`.
- **Consumers:** listed per event below, the same as in [`docs/bc-map.md`](../../../bc-map.md).
- **Delivery:** through the in-memory channel; an event still in it when the Server stops is lost. The later outbox delivers at least once and is required before the first production release (SAD §4, choice 4).
- **Ordering:** don't rely on it.
- **Backwards compatibility:** a new optional field is fine; removing or renaming a field needs a new event.

`IntegrationEvent` already gives every record its own `EventId` (this occurrence, not the planned event) and `OccurredOn` (UTC).

## Event: `EventDeleted`

An owner deleted an event for good.

```csharp
public sealed record EventDeleted(Guid DeletedEventId) : IntegrationEvent;
```

| Field | Type | Origin |
|---|---|---|
| `DeletedEventId` | `Guid` | data-model.md → `Events.Id` |

- **Published:** after the delete has committed; never when the delete answers 404.
- **Origin:** sad.md §6 `Critical flow 2: delete an event and announce it` and `Cross-cutting: deliver EventDeleted` → message `publish EventDeleted with the event id only`.
- **Consumers:** Attendees, Seating Plans, Seating Assistant. Each removes its own data for the event (AC-15). None handles it in this feature; each handler ships with that context's feature.
- **Idempotency:** delete the rows for `DeletedEventId` if there are any; a second delivery finds nothing to do.

## Event: `EventLimitReached`

An account tried to create an event over its event limit.

```csharp
public sealed record EventLimitReached(Guid AccountId) : IntegrationEvent;
```

| Field | Type | Origin |
|---|---|---|
| `AccountId` | `Guid` | the caller (`ICurrentAccount`), the same value as data-model.md → `Events.OwnerId` |

- **Published:** after the refused create has rolled back. There is no saved change to wait for.
- **Origin:** sad.md §6 `Critical flow 1: create an event within the limit` → message `publish EventLimitReached after the rollback`.
- **Consumers:** none yet.
- **Idempotency:** nothing to handle yet. Each refused create publishes one event, so a future consumer must expect several per account.

## When a handler fails

- **Retry:** none until the outbox exists. The failure is logged and traced, and doesn't stop the other handlers.
- **Dead-letter:** none until the outbox exists.
- **Effect for `EventDeleted`:** that context keeps its data for the deleted event (SAD §11, accepted while nothing runs in production).

## Where the records live

- Records: `src/SeatingPlanner.Modules.Events.Contracts/IntegrationEvents/EventDeleted.cs` and `EventLimitReached.cs`
- Handlers: `src/SeatingPlanner.Modules.{Consumer}/IntegrationEvents/EventDeletedHandler.cs`, in each consumer's own feature
