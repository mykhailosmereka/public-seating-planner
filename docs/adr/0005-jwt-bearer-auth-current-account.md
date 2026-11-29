---
status: Accepted
owner: "Architect / Tech Lead"
reviewers: []
updated_at: "2026-11-29"
stage: "00"
ticket: ""
---

# 0005 — Authenticate the API with JWT bearer tokens from Cognito, behind ICurrentAccount

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** project owner (map-architecture foundation session)

## Context

Every endpoint is anonymous today, and `Event` has no owner, so per-account limits (`docs/bc-map.md` § Subscriptions) cannot be enforced. Accounts + Amazon Cognito are planned. A mobile app follows the MVP and must use the same API.

## Decision drivers

- Same API for the SPA and a future mobile app.
- Feature work (owners, limits) must not wait for Cognito.
- Cognito identities never leave the Accounts context (`docs/bc-map.md` § Accounts).

## Considered options

1. **JWT bearer tokens** issued by Cognito, validated by the Server; modules read the caller through `ICurrentAccount`.
2. **Cookie session through the Server** (BFF: the backend keeps the tokens and gives the browser a cookie) — the most secure for a browser, but mobile clients need a second scheme.
3. **Postpone auth** until Accounts is built — fastest now, but every slice would be retrofitted with owner checks later.

## Decision outcome

**Chosen:** option 1.
- `SeatingPlanner.Shared` gets `ICurrentAccount` (`AccountId`). Modules depend only on it, never on claims or Cognito.
- Until Accounts lands, a Development-only authentication scheme in the Server signs every request in as a fixed seeded `AccountId`. It is never registered outside Development.
- When Accounts lands: JWT bearer validation against the Cognito user pool, a fallback policy that requires authentication, and a mapping from Cognito `sub` to `AccountId` inside Accounts.
- Share links (Seating Plans) are the only anonymous endpoints.

## Consequences

**Positive**
- Owner and limit rules can be built and tested now.
- The mobile app needs no new auth scheme.

**Negative**
- The SPA holds tokens in the browser (the Cognito Hosted UI with PKCE limits the exposure; refresh tokens are short-lived). Revisit for a BFF if XSS risk grows.
- The dev scheme is a security risk if it is ever enabled outside Development. A test asserts it is not registered in Production.

**Neutral**
- Workspaces and team members (stretch) extend `ICurrentAccount` later.

## Links

- `docs/bc-map.md` § Accounts, § Subscriptions; ADR-0001
