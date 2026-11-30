using Microsoft.AspNetCore.Authentication;
using SeatingPlanner.Shared.Identity;

namespace SeatingPlanner.Server.Authentication;

internal static class ApiAuthentication
{
    /// <summary>
    /// Authentication, authorization and <see cref="ICurrentAccount"/> for the API (ADR-0005).
    /// Only in Development, every request is signed in as <see cref="DevelopmentAccount.Id"/>.
    /// No fallback policy yet: endpoints stay anonymous until the Accounts module adds JWT bearer.
    /// </summary>
    public static IHostApplicationBuilder AddApiAuthentication(this IHostApplicationBuilder builder)
    {
        var authentication = builder.Services.AddAuthentication();

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.Configure<AuthenticationOptions>(options =>
                options.DefaultScheme = DevelopmentAuthenticationHandler.SchemeName);
            authentication.AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
                DevelopmentAuthenticationHandler.SchemeName, configureOptions: null);
        }

        builder.Services.AddAuthorization();
        builder.Services.AddCurrentAccount();

        return builder;
    }
}
