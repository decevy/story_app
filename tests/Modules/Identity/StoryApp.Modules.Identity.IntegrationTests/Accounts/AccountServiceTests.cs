using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Accounts;

public sealed class AccountServiceTests : IAsyncDisposable
{
    private const string Password = "correct horse battery";

    private readonly AsyncServiceScope _scope;
    private readonly AsyncServiceScope _checkScope;

    public AccountServiceTests(TestAppFactory factory)
    {
        _scope = factory.Services.CreateAsyncScope();
        _checkScope = factory.Services.CreateAsyncScope();

        AccountService = _scope.ServiceProvider.GetRequiredService<AccountService>();

        Db = _checkScope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        Db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    /// <summary>The code under test, in its own scope, as one request would have it.</summary>
    private AccountService AccountService { get; }

    /// <summary>
    /// For checking what was saved: its own DbContext without tracking, so a query always reads the database,
    /// never an object the code under test still holds. Read with a query, not <c>FindAsync</c>.
    /// </summary>
    private IdentityModuleDbContext Db { get; }

    [Fact]
    public async Task Register_WithNewEmail_SavesTheAccount()
    {
        var email = Unique.Email();

        var id = (await AccountService.RegisterAsync(email, "Eline van der Wardt", Password, TestContext.Current.CancellationToken)).Value;

        var user = await Db.Users.SingleAsync(u => u.Id == id.Value, TestContext.Current.CancellationToken);
        user.Email.Should().Be(email);
        user.UserName.Should().Be(email);
        user.PenName.Should().Be("Eline van der Wardt");
        user.PasswordHash.Should().NotBeNullOrEmpty().And.NotContain(Password);
    }

    [Fact]
    public async Task Register_WithEmailAlreadyInUse_ReturnsEmailInUse()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "J.R. Holloway", Password, TestContext.Current.CancellationToken);

        // Email addresses are compared case-insensitively.
        var again = await AccountService.RegisterAsync(
            email.ToUpperInvariant(), "C.A. Ashvale", Password, TestContext.Current.CancellationToken);

        again.Errors.Should().Equal(IdentityErrors.EmailInUse);
    }

    [Fact]
    public async Task Register_WithPenNameInUse_SavesBothAccounts()
    {
        var first = (await AccountService.RegisterAsync(Unique.Email(), "Sophie Lindqvist", Password, TestContext.Current.CancellationToken)).Value;
        var second = (await AccountService.RegisterAsync(Unique.Email(), "Sophie Lindqvist", Password, TestContext.Current.CancellationToken)).Value;

        second.Should().NotBe(first);
    }

    [Theory]
    [InlineData("  Henrik  Solberg ", "Henrik Solberg")]
    [InlineData("Eline   van der Wardt", "Eline van der Wardt")]
    [InlineData("Éline", "Éline")] // "É" as E + combining accent becomes the single character É.
    public async Task Register_WithUntidyPenName_SavesItCleanedUp(string typed, string saved)
    {
        var id = (await AccountService.RegisterAsync(Unique.Email(), typed, Password, TestContext.Current.CancellationToken)).Value;

        var user = await Db.Users.SingleAsync(u => u.Id == id.Value, TestContext.Current.CancellationToken);
        user.PenName.Should().Be(saved);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _checkScope.DisposeAsync();
    }
}
