using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

/// <summary>
/// The Stories module's tables, in its own schema: stories, their writers and their passages.
/// </summary>
internal sealed class StoriesModuleDbContext(DbContextOptions<StoriesModuleDbContext> options) : DbContext(options)
{
    public const string Schema = "stories";

    /// <summary>The shadow foreign key from a writer to its story; the domain's writer doesn't know its story.</summary>
    private const string WriterStoryId = "StoryId";

    /// <summary>The shadow foreign key from a passage to its story; the domain's passage doesn't know its story.</summary>
    internal const string PassageStoryId = "StoryId";

    /// <summary>The unique index on a passage's story and number, named so a violation of it can be recognized.</summary>
    internal const string PassageNumberIndex = "ix_passages_story_id_number";

    /// <summary>The field behind <see cref="Passage.Segments"/>.</summary>
    private const string PassageSegments = "_segments";

    public DbSet<Story> Stories => Set<Story>();

    public DbSet<Passage> Passages => Set<Passage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<StoryId>().HaveConversion<GuidIdConverter<StoryId>>();
        configurationBuilder.Properties<PassageId>().HaveConversion<GuidIdConverter<PassageId>>();
        configurationBuilder.Properties<WriterId>().HaveConversion<GuidIdConverter<WriterId>>();
        configurationBuilder.Properties<UserId>().HaveConversion<GuidIdConverter<UserId>>();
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
        });

        modelBuilder.Entity<Writer>(writer =>
        {
            writer.ToTable("writers");
            writer.Property(w => w.Id).ValueGeneratedNever();
            writer.Property(w => w.Kind);
            // No foreign key to Identity's users (ADR-0002): a writer's user_id is only a copy of the id.
            writer.Property(w => w.UserId);
            writer.Property(w => w.Position);
            // A writer belongs to one story, but the domain's writer doesn't know which: story_id is a shadow foreign key.
            writer.HasOne<Story>().WithMany(s => s.Writers)
                .HasForeignKey(WriterStoryId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            writer.HasIndex(WriterStoryId, nameof(Writer.Position)).IsUnique();
        });

        modelBuilder.Entity<Passage>(passage =>
        {
            passage.ToTable("passages");
            passage.Property(p => p.Id).ValueGeneratedNever();
            passage.Property(p => p.Number);
            passage.Property(p => p.WriterId);
            passage.Property(p => p.SeamBefore);
            passage.Ignore(p => p.SeamAfter);
            // Segments are always read and written with their passage, so they are a jsonb column, not a table.
            // A complex collection must be an IList<T>, so the list behind the read-only Segments is mapped instead.
            passage.Ignore(p => p.Segments);
            passage.ComplexCollection<List<Segment>, Segment>(PassageSegments, segments =>
            {
                segments.ToJson("segments");
                // The snake_case naming convention covers columns, not JSON keys, so they are named here.
                segments.Property(s => s.Text).HasJsonPropertyName("text");
                segments.Property(s => s.SeamAfter).HasJsonPropertyName("seam_after");
            });
            // The story doesn't hold its passages, so the relationship has no navigation on either side.
            passage.HasOne<Story>().WithMany()
                .HasForeignKey(PassageStoryId).IsRequired().OnDelete(DeleteBehavior.Cascade);
            // One passage per place in the story: a second save from the same loaded story is stopped here.
            passage.HasIndex(PassageStoryId, nameof(Passage.Number)).IsUnique().HasDatabaseName(PassageNumberIndex);
            // The writer is one of the story's writers; the domain checks that, the key keeps it a real writer.
            passage.HasOne<Writer>().WithMany()
                .HasForeignKey(p => p.WriterId).IsRequired().OnDelete(DeleteBehavior.NoAction);
        });
    }
}
