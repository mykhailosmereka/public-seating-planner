---
status: Accepted
owner: "Mykhailo Smereka"
reviewers: []
updated_at: "2026-12-13"
feature_size: M
stage: "04-05"
ticket: ""
---

# 0011 — Rate-limit event edits per account with ASP.NET Core's built-in fixed-window limiter

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** Mykhailo Smereka (architecture-design walk for `events`)

## Context

PRD §6.1 limits edits to 10 per minute per account against spam; AC-07b refuses the next edit with "try again shortly" and saves nothing. Nothing in the repo rate-limits yet, so this sets the pattern: where the limiter is wired (the Server is the composition root), where a module declares its policy, and what the refusal looks like.

## Decision drivers

- AC-07b: over 10 edits in a minute → nothing saved, "try again shortly".
- No new packages; permissive licenses only (`AGENTS.md` § Dependencies).
- One Server instance in Development (SAD §7); modules never read claims, only `ICurrentAccount` (ADR-0005).

## Considered options

1. **Built-in limiter, sliding window** — `Microsoft.AspNetCore.RateLimiting` (in the shared framework), 60 s split into 6 segments, partitioned by account, in memory.
2. **Count saved edits in the database** — an edit-log table in the `events` schema, counted before each save; exact and multi-instance safe, at the cost of an extra write per edit and a cleanup.
3. **Built-in limiter, fixed window** — same middleware, a window of 1 minute that resets as a whole.

## Decision outcome

**Chosen:** option 3, the simplest setup that meets AC-07b for an anti-spam rule.

- The Server calls `AddRateLimiter` and `UseRateLimiter` once (after authentication), with `RejectionStatusCode` 429 and a ProblemDetails body "Too many changes. Try again shortly." plus `Retry-After`.
- The Events module adds its policy `events-edit` in `AddEventsModule`: `RateLimitPartition.GetFixedWindowLimiter` keyed by `ICurrentAccount.AccountId` (resolved from the request's services), `PermitLimit = 10`, `Window = 1 minute`, `QueueLimit = 0`.
- Only the update-details endpoint has `.RequireRateLimiting("events-edit")`. Create (capped by the event limit) and delete are not rate-limited.
- A refused request never reaches the handler, so nothing is saved.

## Consequences

**Positive**
- No package, no table; a few lines in the Server and the module. Later modules add their own named policies the same way.

**Negative**
- Fixed-window burst: up to 20 edits can pass within a few seconds around a window boundary, so "10 per minute" holds per window, not over every rolling minute.
- Counters live in one Server's memory: they reset on restart and are not shared between instances (SAD §7, §11).
- An edit refused for validation still uses a permit, so an owner who makes many invalid saves is limited earlier than "10 saved edits".

**Neutral**
- Switching to a sliding window later changes one options object.

## Links

- PRD: [[../PRD.md]] (§6.1 abuse cases, AC-07b)
- SAD: [[../sad.md]] §8
- Related ADR: project [ADR-0005](../../../adr/0005-jwt-bearer-auth-current-account.md) (`ICurrentAccount`)
