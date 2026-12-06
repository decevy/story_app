using System.Buffers.Text;
using System.Security.Cryptography;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Ids;
using StoryApp.Modules.Identity.Application.Sessions;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Sessions;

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

    /// <summary>For checking what was saved; see <see cref="Accounts.AccountServiceTests"/>.</summary>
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
        started.RefreshToken.ExpiresAt.Should().BeCloseTo(before.AddDays(14), TimeSpan.FromMinutes(1));

        // The token is "<session id>.<secret>"; the database holds only the hash of the secret.
        var parts = started.RefreshToken.Value.Split('.');
        parts.Should().HaveCount(2);
        parts[0].Should().Be(started.Id.Value.ToString());
        var secret = Base64Url.DecodeFromChars(parts[1]);
        secret.Should().HaveCount(32);

        var session = await Db.Sessions.SingleAsync(s => s.Id == started.Id.Value, Ct);
        session.UserId.Should().Be(userId.Value);
        session.RefreshTokenHash.Should().Equal(SHA256.HashData(secret));
        session.ExpiresAt.Should().BeCloseTo(started.RefreshToken.ExpiresAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task LogIn_WithCorrectPassword_ReturnsAccessTokenForTheUser()
    {
        var email = Unique.Email();
        var userId = (await AccountService.RegisterAsync(email, "C.A. Ashvale", Password, Ct)).Value;

        var started = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        new JsonWebToken(started.AccessToken.Value).Subject.Should().Be(userId.Value.ToString());
        started.AccessToken.ExpiresAt.Should().BeBefore(started.RefreshToken.ExpiresAt);
    }

    [Fact]
    public async Task LogIn_TokensAreLeftOutOfToString()
    {
        var (_, started) = await RegisterAndLogInAsync();

        // What a log line would show, should anyone log the result.
        var text = started.ToString();

        text.Should().NotContain(started.RefreshToken.Value);
        text.Should().NotContain(started.AccessToken.Value);
        text.Should().Contain("ExpiresAt");
    }

    [Fact]
    public async Task LogIn_Twice_StartsTwoSessions()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "J.R. Holloway", Password, Ct);

        var first = (await SessionService.LogInAsync(email, Password, Ct)).Value;
        var second = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        second.Id.Should().NotBe(first.Id);
        second.RefreshToken.Value.Should().NotBe(first.RefreshToken.Value);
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

    [Fact]
    public async Task Refresh_WithCurrentToken_ReturnsNewTokensForTheSameSession()
    {
        var (userId, first) = await RegisterAndLogInAsync();

        var second = (await SessionService.RefreshAsync(first.RefreshToken.Value, Ct)).Value;

        second.Id.Should().Be(first.Id);
        second.UserId.Should().Be(userId);
        second.RefreshToken.Value.Should().NotBe(first.RefreshToken.Value);
        second.RefreshToken.ExpiresAt.Should().BeOnOrAfter(first.RefreshToken.ExpiresAt);
        new JsonWebToken(second.AccessToken.Value).Subject.Should().Be(userId.Value.ToString());

        var session = await Db.Sessions.SingleAsync(s => s.Id == first.Id.Value, Ct);
        session.ExpiresAt.Should().BeCloseTo(second.RefreshToken.ExpiresAt, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Refresh_WithReplacedToken_EndsTheSession()
    {
        var (_, first) = await RegisterAndLogInAsync();
        var second = (await SessionService.RefreshAsync(first.RefreshToken.Value, Ct)).Value;

        // The first token again: someone holds a copy.
        var reused = await SessionService.RefreshAsync(first.RefreshToken.Value, Ct);

        reused.Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
        (await SessionService.RefreshAsync(second.RefreshToken.Value, Ct)).Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
        (await Db.Sessions.AnyAsync(s => s.Id == first.Id.Value, Ct)).Should().BeFalse();
    }

    [Fact]
    public async Task Refresh_WithExpiredSession_ReturnsInvalidAndDeletesIt()
    {
        var (_, started) = await RegisterAndLogInAsync();
        await Db.Sessions
            .Where(s => s.Id == started.Id.Value)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);

        var result = await SessionService.RefreshAsync(started.RefreshToken.Value, Ct);

        result.Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
        (await Db.Sessions.AnyAsync(s => s.Id == started.Id.Value, Ct)).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-token")]
    [InlineData("0193f2a4-7c1e-7b2a-9d3f-1a2b3c4d5e6f.")]
    [InlineData("00000000-0000-0000-0000-000000000000.Xk9vQ2pLXk9vQ2pLXk9vQ2pLXk9vQ2pLXk9vQ2pLXk8")]
    [InlineData("0193f2a4-7c1e-7b2a-9d3f-1a2b3c4d5e6f.too-short")]
    [InlineData("a.b.c")]
    public async Task Refresh_WithMalformedToken_ReturnsInvalid(string token)
    {
        var result = await SessionService.RefreshAsync(token, Ct);

        result.Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task Refresh_WithUnknownSession_ReturnsInvalid()
    {
        var token = $"{Guid.CreateVersion7()}.{Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32))}";

        var result = await SessionService.RefreshAsync(token, Ct);

        result.Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task LogOut_WithCurrentToken_EndsTheSession()
    {
        var (_, started) = await RegisterAndLogInAsync();

        await SessionService.LogOutAsync(started.RefreshToken.Value, Ct);

        (await Db.Sessions.AnyAsync(s => s.Id == started.Id.Value, Ct)).Should().BeFalse();
        (await SessionService.RefreshAsync(started.RefreshToken.Value, Ct)).Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task LogOut_WithReplacedToken_EndsTheSession()
    {
        var (_, first) = await RegisterAndLogInAsync();
        var second = (await SessionService.RefreshAsync(first.RefreshToken.Value, Ct)).Value;

        await SessionService.LogOutAsync(first.RefreshToken.Value, Ct);

        (await Db.Sessions.AnyAsync(s => s.Id == first.Id.Value, Ct)).Should().BeFalse();
        (await SessionService.RefreshAsync(second.RefreshToken.Value, Ct)).Errors.Should().Equal(IdentityErrors.InvalidRefreshToken);
    }

    [Fact]
    public async Task LogOut_LeavesOtherSessionsOfTheUserAlone()
    {
        var email = Unique.Email();
        await AccountService.RegisterAsync(email, "Mara Okonkwo", Password, Ct);
        var phone = (await SessionService.LogInAsync(email, Password, Ct)).Value;
        var laptop = (await SessionService.LogInAsync(email, Password, Ct)).Value;

        await SessionService.LogOutAsync(phone.RefreshToken.Value, Ct);

        (await Db.Sessions.AnyAsync(s => s.Id == laptop.Id.Value, Ct)).Should().BeTrue();
    }

    [Theory]
    [InlineData("not-a-token")]
    [InlineData("0193f2a4-7c1e-7b2a-9d3f-1a2b3c4d5e6f.Xk9vQ2pLXk9vQ2pLXk9vQ2pLXk9vQ2pLXk9vQ2pLXk8")]
    public async Task LogOut_WithMalformedOrUnknownToken_DoesNothing(string token)
    {
        var act = () => SessionService.LogOutAsync(token, Ct);

        await act.Should().NotThrowAsync();
    }

    private async Task<(UserId UserId, SessionTokens Tokens)> RegisterAndLogInAsync()
    {
        var email = Unique.Email();
        var userId = (await AccountService.RegisterAsync(email, "Sophie Lindqvist", Password, Ct)).Value;
        return (userId, (await SessionService.LogInAsync(email, Password, Ct)).Value);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _checkScope.DisposeAsync();
    }
}
