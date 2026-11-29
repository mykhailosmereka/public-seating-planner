# Accounts (Generic context)

Not built yet: this folder holds only this README until the module is created.

## Why this context
Who the users are. An account is the local mirror of an Amazon Cognito identity: it changes only when someone signs up or leaves, and no other context needs more than an `AccountId`. Cognito stays behind this context's anti-corruption layer.

## Vocabulary
- **Account**: a user of the app: id, Cognito subject id, email, display name.
- **Sign-up**: a confirmed Cognito registration; it becomes `AccountRegistered`.
- **AccountId**: the only thing other contexts know about a user, read through `ICurrentAccount`.
- ***Workspace* / *Team member***: *(stretch)* shared work between several accounts.

## Publishes
- `AccountRegistered`
- `AccountDeleted`
- *(stretch)* `WorkspaceCreated`, `TeamMemberInvited`, `InvitationAccepted`, `TeamMemberRemoved`

## Listens to
- Nothing.

Source of truth: [`docs/bc-map.md`](../../docs/bc-map.md). Rules for modules: [`.claude/rules/backend-modules.md`](../../.claude/rules/backend-modules.md).
