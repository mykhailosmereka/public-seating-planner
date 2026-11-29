namespace SeatingPlanner.Shared.Identity;

/// <summary>
/// The account the current request runs as (ADR-0005). Modules depend only on this, never on claims,
/// tokens or Cognito. Register it with <see cref="CurrentAccountServiceCollectionExtensions.AddCurrentAccount"/>.
/// </summary>
public interface ICurrentAccount
{
    /// <summary>The caller's account id.</summary>
    /// <exception cref="InvalidOperationException">The request is not authenticated as an account.</exception>
    Guid AccountId { get; }
}
