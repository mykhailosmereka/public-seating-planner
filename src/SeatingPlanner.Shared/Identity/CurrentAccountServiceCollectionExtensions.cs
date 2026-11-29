using Microsoft.Extensions.DependencyInjection;

namespace SeatingPlanner.Shared.Identity;

public static class CurrentAccountServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICurrentAccount"/>, read from the current request's user.</summary>
    public static IServiceCollection AddCurrentAccount(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentAccount, ClaimsCurrentAccount>();

        return services;
    }
}
