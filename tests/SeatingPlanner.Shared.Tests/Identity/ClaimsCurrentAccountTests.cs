using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SeatingPlanner.Shared.Identity;

namespace SeatingPlanner.Shared.Tests.Identity;

public sealed class ClaimsCurrentAccountTests
{
    private static readonly Guid _accountId = Guid.Parse("01a1ca7a-a000-7000-8000-0000000000aa");

    [Fact]
    public void AccountId_WithAccountIdClaim_ReturnsTheClaimValue()
    {
        // Arrange
        var currentAccount = CurrentAccountFor(Authenticated(new Claim(AccountClaimTypes.AccountId, _accountId.ToString())));

        // Act
        var accountId = currentAccount.AccountId;

        // Assert
        accountId.ShouldBe(_accountId);
    }

    [Fact]
    public void AccountId_WithoutHttpContext_Throws()
    {
        // Arrange
        var currentAccount = new ClaimsCurrentAccount(new HttpContextAccessor());

        // Act
        Action act = () => _ = currentAccount.AccountId;

        // Assert
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain("not authenticated");
    }

    [Fact]
    public void AccountId_WithAnonymousUser_Throws()
    {
        // Arrange
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AccountClaimTypes.AccountId, _accountId.ToString())]));
        var currentAccount = CurrentAccountFor(anonymous);

        // Act
        Action act = () => _ = currentAccount.AccountId;

        // Assert
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain("not authenticated");
    }

    [Fact]
    public void AccountId_WithAuthenticatedUserWithoutTheClaim_Throws()
    {
        // Arrange
        var currentAccount = CurrentAccountFor(Authenticated(new Claim(ClaimTypes.Name, "someone")));

        // Act
        Action act = () => _ = currentAccount.AccountId;

        // Assert
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain(AccountClaimTypes.AccountId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void AccountId_WithInvalidClaimValue_Throws(string value)
    {
        // Arrange
        var currentAccount = CurrentAccountFor(Authenticated(new Claim(AccountClaimTypes.AccountId, value)));

        // Act
        Action act = () => _ = currentAccount.AccountId;

        // Assert
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain(AccountClaimTypes.AccountId);
    }

    private static ClaimsPrincipal Authenticated(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, authenticationType: "Test"));

    private static ClaimsCurrentAccount CurrentAccountFor(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
