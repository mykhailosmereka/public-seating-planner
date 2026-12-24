<!-- Template for design-api — copied to docs/features/<slug>/contracts/events.md ONLY when the -->
<!-- feature publishes or handles integration events (a sad.md §6 sequence with a <message-bus> -->
<!-- participant). One `## Event` block per event in the sequences. Names use the domain language -->
<!-- of docs/bc-map.md. Delete this file if the feature has no integration events. -->
---
status: Draft
owner: "<Backend Lead>"
reviewers: []
updated_at: "<YYYY-MM-DD>"
feature_size: M
---

# Events — <feature>

Integration events (ADR-0003) for the flows drawn in `sad.md` §6. Each event is a fact one module
publishes; other modules handle it. Like the OpenAPI contract, this is **derived** from the
sequences — every event here maps to a publish or deliver message in a §6 diagram.

## Channel: in-process

- **Publisher:** `<Module>` — the module that owns the data. It publishes after its own `SaveChangesAsync` succeeded.
- **Consumers:** `<modules that handle it>`, the same as under "Consumes" in `docs/bc-map.md`.
- **Delivery:** through the in-memory channel; an event still in it when the Server stops is lost. The later outbox delivers at least once.
- **Ordering:** don't rely on it.

## Event: `<EventName>`

<!-- A past-tense name: EventDeleted, AttendeeRemoved. -->

```csharp
public sealed record <EventName>(Guid <EntityId>) : IntegrationEvent;
```

<!-- IntegrationEvent already has EventId (the id of this occurrence) and OccurredOn (UTC). Never -->
<!-- name your own field EventId or OccurredOn: C# then silently drops the value you pass in. For -->
<!-- the id of an Event, write e.g. DeletedEventId. -->

| Field | Type | Origin |
|---|---|---|
| `<EntityId>` | `Guid` | data-model.md → `<Entity>.Id` |

- **Content:** ids and values only — never entities, names, notes or other personal data.
- **Origin:** sad.md §6 `<flow name>` → message `<publish ...>`.
- **Backwards-compat policy:** additive-only — a new optional field is fine; removing or renaming
  a field needs a new event.

## Idempotency & retry

- **Idempotency:** handling the same event twice gives the same result as once — `<how: delete if it exists, upsert, or check a unique key>`.
- **Retry:** none until the outbox exists; a failing handler is logged and traced, and doesn't stop the others.
- **Dead-letter:** none until the outbox exists.

## Where the record lives

- Record: `src/SeatingPlanner.Modules.<Publisher>.Contracts/IntegrationEvents/<EventName>.cs`
- Handler: `src/SeatingPlanner.Modules.<Consumer>/IntegrationEvents/<EventName>Handler.cs`
