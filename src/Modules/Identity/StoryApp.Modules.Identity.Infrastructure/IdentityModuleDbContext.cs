using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Identity.Application.Users;
using StoryApp.Modules.Identity.Infrastructure.Sessions;
using StoryApp.Modules.Identity.Infrastructure.Users;

namespace StoryApp.Modules.Identity.Infrastructure;

/// <summary>
/// The Identity module's tables, in its own schema: users (without roles) and their sessions.
/// </summary>
internal sealed class IdentityModuleDbContext(DbContextOptions<IdentityModuleDbContext> options)
    : IdentityUserContext<StoredUser, Guid>(options)
{
    public const string Schema = "identity";

    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema(Schema);

        builder.Entity<StoredUser>(user =>
        {
            user.ToTable("users");
            user.Property(u => u.PenName).HasMaxLength(PenNameRules.MaxLength);
            // Identity names these two indexes itself; renamed to match the snake_case convention.
            user.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
            // Identity checks this too, but only the database can stop two registrations at the same moment.
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_users_normalized_email").IsUnique();
        });
        builder.Entity<Session>(session =>
        {
            session.ToTable("sessions");
            session.HasOne<StoredUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
    }
}
