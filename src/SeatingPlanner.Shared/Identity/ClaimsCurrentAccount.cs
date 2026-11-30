using Microsoft.AspNetCore.Http;

namespace SeatingPlanner.Shared.Identity;

/// <summary>Reads <see cref="AccountClaimTypes.AccountId"/> from the authenticated user of the current request.</summary>
internal sealed class ClaimsCurrentAccount(IHttpContextAccessor httpContextAccessor) : ICurrentAccount
{
    public Guid AccountId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true)
            {
                throw new InvalidOperationException("The request is not authenticated, so it has no current account.");
            }

            var value = user.FindFirst(AccountClaimTypes.AccountId)?.Value;

            return Guid.TryParse(value, out var accountId) && accountId != Guid.Empty
                ? accountId
                : throw new InvalidOperationException(
                    $"The authenticated user has no valid '{AccountClaimTypes.AccountId}' claim.");
        }
    }
}
