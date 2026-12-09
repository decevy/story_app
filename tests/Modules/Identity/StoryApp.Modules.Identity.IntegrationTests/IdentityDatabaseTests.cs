using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StoryApp.Modules.Identity.Infrastructure;
using StoryApp.Modules.Identity.Infrastructure.Users;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests;

public sealed class IdentityDatabaseTests : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public IdentityDatabaseTests(HostFactory factory)
    {
        _scope = factory.Services.CreateAsyncScope();

        Db = _scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();
    }

    /// <summary>The code under test here: the module's DbContext and the database behind it.</summary>
    private IdentityModuleDbContext Db { get; }

    [Fact]
    public async Task Migrations_OnEmptyDatabase_AreAllApplied()
    {
        var pending = await Db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);

        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveUser_WithEmailAlreadyInUse_IsRejectedByTheDatabase()
    {
        var email = Unique.Email();
        await AddUserDirectlyAsync(email);

        // Bypasses Identity's own check, as two registrations at the same moment would.
        var secondUser = () => AddUserDirectlyAsync(email);

        var exception = await secondUser.Should().ThrowAsync<DbUpdateException>();
        exception.WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }

    private async Task AddUserDirectlyAsync(string email)
    {
        Db.Users.Add(new StoredUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PenName = "Henrik Solberg",
        });
        await Db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
    }
}
