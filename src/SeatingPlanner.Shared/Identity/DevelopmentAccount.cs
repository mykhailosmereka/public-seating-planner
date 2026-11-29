namespace SeatingPlanner.Shared.Identity;

/// <summary>
/// The one account every request runs as in Development, until the Accounts module exists (ADR-0005).
/// Dev seed data that needs an owner uses the same id.
/// </summary>
public static class DevelopmentAccount
{
    /// <summary>Fixed UUIDv7-shaped id, stable across database resets.</summary>
    public static readonly Guid Id = Guid.Parse("01a1ca7a-a000-7000-8000-000000000001");
}
