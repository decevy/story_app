using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StoryApp.Modules.Identity.Infrastructure;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests;

public sealed class IdentityDatabaseTests(TestAppFactory factory)
{
    [Fact]
    public async Task Migrations_OnEmptyDatabase_AreAllApplied()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);

        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveUser_WithEmailAlreadyInUse_IsRejectedByTheDatabase()
    {
        var email = Unique.Email();
        await AddUserDirectlyAsync(Unique.UserName(), email);

        // Bypasses Identity's own check, as two registrations at the same moment would.
        var secondUser = () => AddUserDirectlyAsync(Unique.UserName(), email);

        var exception = await secondUser.Should().ThrowAsync<DbUpdateException>();
        exception.WithInnerException<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
    }

    private async Task AddUserDirectlyAsync(string userName, string email)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityModuleDbContext>();

        db.Users.Add(new User
        {
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
