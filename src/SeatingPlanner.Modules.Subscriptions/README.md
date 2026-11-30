# Subscriptions (Generic context)

Not built yet: this folder holds only this README until the module is created.

## Why this context
What a user's tier allows. Tiers, limits and AI credits are commercial rules that change for business reasons, independently of seating. Other contexts count their own data and compare it with the limits read from here; AI credits are counted here because one pool serves every AI feature.

## Vocabulary
- **Subscription**: an account's tier and start date.
- **Tier**: `Free` in the MVP; paid tiers later. Never called a "plan".
- **Limit**: a number a tier allows (events, attendees, plans, tables, seats).
- **AI credit**: the unit AI features are paid with: one monthly pool per account, reserved before a call, then consumed or released.

## Publishes
- `AiCreditsExhausted` (no consumer yet)

## Listens to
- `AccountRegistered` (starts the Free subscription)
- `AccountDeleted`

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
