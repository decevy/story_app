using System.Buffers.Text;
using System.Security.Cryptography;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests;

public sealed class SessionServiceTests : IAsyncDisposable
{
    private const string Password = "correct horse battery";

    private readonly AsyncServiceScope _scope;
    private readonly AsyncServiceScope _checkScope;

    public SessionServiceTests(TestAppFactory factory)
    {
        _scope = factory.Services.CreateAsyncScope();
        _checkScope = factory.Services.CreateAsyncScope();

        AccountService = _scope.ServiceProvider.GetRequiredService<AccountService>();
        SessionService = _scope.ServiceProvider.GetRequiredService<SessionService>();

        Db = _checkScope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
        Db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    /// <summary>For creating the accounts to log in with.</summary>
    private AccountService AccountService { get; }

    /// <summary>The code under test, in its own scope, as one request would have it.</summary>
    private SessionService SessionService { get; }

    /// <summary>For checking what was saved; see <see cref="AccountServiceTests"/>.</summary>
    private IdentityModuleDbContext Db { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LogIn_WithCorrectPassword_SavesSessionWithHashOfSecret()
    {
        var email = Unique.Email();
        var userId = (await AccountService.RegisterAsync(email, "Eline van der Wardt", Password, Ct)).Value;
        var before = DateTimeOffset.UtcNow;

        var started = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        started.UserId.Should().Be(userId);
        started.ExpiresAt.Should().BeCloseTo(before.AddDays(14), TimeSpan.FromMinutes(1));

        // The token is "<session id>.<secret>"; the database holds only the hash of the secret.
        var parts = started.RefreshToken.Split('.');
        parts.Should().HaveCount(2);
        parts[0].Should().Be(started.Id.Value.ToString());
        var secret = Base64Url.DecodeFromChars(parts[1]);
        secret.Should().HaveCount(32);

        var session = await Db.Sessions.SingleAsync(s => s.Id == started.Id.Value, Ct);
        session.UserId.Should().Be(userId.Value);
        session.TokenHash.Should().Equal(SHA256.HashData(secret));
        session.ExpiresAt.Should().BeCloseTo(started.ExpiresAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task LogIn_WithCorrectPassword_ReturnsAccessTokenForTheUser()
    {
        var email = Unique.Email();
        var userId = (await AccountService.RegisterAsync(email, "C.A. Ashvale", Password, Ct)).Value;

        var started = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        new JsonWebToken(started.AccessToken.Value).Subject.Should().Be(userId.Value.ToString());
        started.AccessToken.ExpiresAt.Should().BeBefore(started.ExpiresAt);
    }

    [Fact]
    public async Task LogIn_Twice_StartsTwoSessions()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "J.R. Holloway", Password, Ct);

        var first = (await SessionService.LogInAsync(email, Password, Ct)).Value;
        var second = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        second.Id.Should().NotBe(first.Id);
        second.RefreshToken.Should().NotBe(first.RefreshToken);
    }

    [Fact]
    public async Task LogIn_WithWrongPassword_ReturnsInvalidCredentials()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "Sophie Lindqvist", Password, Ct);

        var result = await SessionService.LogInAsync(email, "wrong password", Ct);

        result.Errors.Should().Equal(IdentityErrors.InvalidCredentials);
    }

    [Fact]
    public async Task LogIn_WithUnknownEmail_ReturnsInvalidCredentials()
    {
        var result = await SessionService.LogInAsync(Unique.Email(), Password, Ct);

        result.Errors.Should().Equal(IdentityErrors.InvalidCredentials);
    }

    [Fact]
    public async Task LogIn_AfterFiveWrongPasswords_ReturnsLockedOutEvenWithCorrectPassword()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "Henrik Solberg", Password, Ct);

        for (var attempt = 1; attempt < 5; attempt++)
        {
            (await SessionService.LogInAsync(email, "wrong password", Ct)).Errors.Should().Equal(IdentityErrors.InvalidCredentials);
        }

        // The fifth failure locks the account (Identity's default).
        (await SessionService.LogInAsync(email, "wrong password", Ct)).Errors.Should().Equal(IdentityErrors.LockedOut);
        (await SessionService.LogInAsync(email, Password, Ct)).Errors.Should().Equal(IdentityErrors.LockedOut);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _checkScope.DisposeAsync();
    }
}
