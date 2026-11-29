using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using SeatingPlanner.Shared.Identity;

namespace SeatingPlanner.Server.Authentication;

/// <summary>
/// Development only (ADR-0005): signs every request in as <see cref="DevelopmentAccount.Id"/>, until the
/// Accounts module brings JWT bearer validation. <see cref="ApiAuthentication"/> never registers it outside Development.
/// </summary>
internal sealed class DevelopmentAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Development";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(AccountClaimTypes.AccountId, DevelopmentAccount.Id.ToString()),
                new Claim(ClaimTypes.Name, "Development account"),
            ],
            SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
