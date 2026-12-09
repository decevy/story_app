using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

/// <summary>
/// The Stories module's tables, in its own schema: stories and their writers.
/// </summary>
internal sealed class StoriesModuleDbContext(DbContextOptions<StoriesModuleDbContext> options) : DbContext(options)
{
    public const string Schema = "stories";

    /// <summary>
    /// The shadow property on a writer that holds its place in the turn order: 0 for the first writer.
    /// The domain keeps the order as the order of <see cref="Story.Writers"/>; storage sets this from it.
    /// </summary>
    public const string WriterPosition = "Position";

    /// <summary>The shadow foreign key from a writer to its story; the domain's writer doesn't know its story.</summary>
    private const string WriterStoryId = "StoryId";

    public DbSet<Story> Stories => Set<Story>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.RegisterAllInStoriesIdConverters();
        configurationBuilder.Properties<WriterKind>().HaveConversion<SnakeCaseEnumConverter<WriterKind>>();
        configurationBuilder.Properties<Seam>().HaveConversion<SnakeCaseEnumConverter<Seam>>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Story>(story =>
        {
            story.ToTable("stories");
            story.Property(s => s.Id).ValueGeneratedNever();
            // Get-only properties are not mapped by convention; the constructor sets them.
            story.Property(s => s.Title);
            story.Ignore(s => s.CurrentWriter);
            // No foreign key to Identity's users (ADR-0002): a writer's user_id is only a copy of the id.
            story.HasMany(s => s.Writers).WithOne().HasForeignKey(WriterStoryId).IsRequired().OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Writer>(writer =>
        {
            writer.ToTable("writers");
            writer.Property(w => w.Id).ValueGeneratedNever();
            writer.Property(w => w.Kind);
            writer.Property(w => w.UserId);
            writer.Property<int>(WriterPosition);
            writer.HasIndex(WriterStoryId, WriterPosition).IsUnique();
        });
    }
}
