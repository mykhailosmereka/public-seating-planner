using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SeatingPlanner.Server.Authentication;
using SeatingPlanner.Shared.Identity;

namespace SeatingPlanner.Server.Tests.Authentication;

public sealed class ApiAuthenticationTests
{
    [Fact]
    public async Task AddApiAuthentication_InDevelopment_RegistersTheDevelopmentSchemeAsDefault()
    {
        // Arrange
        var builder = CreateBuilder(Environments.Development);

        // Act
        builder.AddApiAuthentication();

        // Assert
        await using var app = builder.Build();
        var schemes = app.Services.GetRequiredService<IAuthenticationSchemeProvider>();
        (await schemes.GetSchemeAsync(DevelopmentAuthenticationHandler.SchemeName)).ShouldNotBeNull();
        (await schemes.GetDefaultAuthenticateSchemeAsync()).ShouldNotBeNull().Name.ShouldBe(DevelopmentAuthenticationHandler.SchemeName);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task AddApiAuthentication_OutsideDevelopment_DoesNotRegisterTheDevelopmentScheme(string environment)
    {
        // Arrange
        var builder = CreateBuilder(environment);

        // Act
        builder.AddApiAuthentication();

        // Assert
        await using var app = builder.Build();
        var schemes = app.Services.GetRequiredService<IAuthenticationSchemeProvider>();
        (await schemes.GetSchemeAsync(DevelopmentAuthenticationHandler.SchemeName)).ShouldBeNull();
        (await schemes.GetAllSchemesAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task AuthenticateAsync_InDevelopment_SignsInAsTheDevelopmentAccount()
    {
        // Arrange
        var builder = CreateBuilder(Environments.Development);
        builder.AddApiAuthentication();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;

        // Act
        var result = await httpContext.AuthenticateAsync();

        // Assert
        result.Succeeded.ShouldBeTrue();
        httpContext.User = result.Principal!;
        scope.ServiceProvider.GetRequiredService<ICurrentAccount>().AccountId.ShouldBe(DevelopmentAccount.Id);
    }

    private static WebApplicationBuilder CreateBuilder(string environment) =>
        WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
}
