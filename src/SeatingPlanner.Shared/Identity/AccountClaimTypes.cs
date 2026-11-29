namespace SeatingPlanner.Shared.Identity;

/// <summary>Claim types the API's authentication schemes put on the signed-in user.</summary>
public static class AccountClaimTypes
{
    /// <summary>The caller's <see cref="ICurrentAccount.AccountId"/>, as a GUID string.</summary>
    public const string AccountId = "account_id";
}
