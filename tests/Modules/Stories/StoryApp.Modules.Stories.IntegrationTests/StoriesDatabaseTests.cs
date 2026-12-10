using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Infrastructure;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests;

public sealed class StoriesDatabaseTests : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public StoriesDatabaseTests(HostFactory factory)
    {
        _scope = factory.Services.CreateAsyncScope();

        Stories = _scope.ServiceProvider.GetRequiredService<IStories>();
        Db = _scope.ServiceProvider.GetRequiredService<StoriesModuleDbContext>();
    }

    /// <summary>For saving a story to look at.</summary>
    private IStories Stories { get; }

    /// <summary>The code under test here: the module's DbContext and the database behind it.</summary>
    private StoriesModuleDbContext Db { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migrations_OnEmptyDatabase_AreAllApplied()
    {
        var pending = await Db.Database.GetPendingMigrationsAsync(Ct);

        pending.Should().BeEmpty();
    }

    [Fact]
    public void Migrations_ComparedToModel_HaveNoMissingChanges()
    {
        // A model change without a migration would otherwise go unnoticed: the database would just lack it.
        Db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public async Task Add_StoryWithHumanAndAi_StoresWriterKindsAsText()
    {
        var story = Story.Create("The Glass Orchard", [Writer.ForUser(UserId.From(Guid.CreateVersion7())), Writer.ForAi()]);
        await Stories.AddAsync(story, Ct);

        var kinds = await Db.Database
            .SqlQuery<string>($"""SELECT kind AS "Value" FROM stories.writers WHERE story_id = {story.Id.Value} ORDER BY position""")
            .ToListAsync(Ct);

        kinds.Should().Equal("human", "ai");
    }

    [Fact]
    public async Task AddPassage_TwoPassages_StoresNumbersWritersSeamsAndSegmentsInOrder()
    {
        var first = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
        var ai = Writer.ForAi();
        var story = Story.Create("The Copper Bell", [first, ai]);
        await Stories.AddAsync(story, Ct);
        var loaded = await Stories.FindAsync(story.Id, Ct) ?? throw new InvalidOperationException("The story was not saved.");

        var firstSaved = await Stories.AddPassageAsync(loaded, loaded.WritePassage(first.Id, null, [
            new Segment("The bell rang once.", Seam.Inline),
            new Segment("Then it was quiet.", Seam.Paragraph),
        ]), Ct);
        var secondSaved = await Stories.AddPassageAsync(loaded, loaded.WritePassage(ai.Id, Seam.Section, [
            new Segment("Years later, it rang again.", Seam.Chapter),
        ]), Ct);

        var rows = await Db.Database
            .SqlQuery<string>($"""
                SELECT number || ' ' || writer_id || ' ' || seam_before || ' ' || segments::text AS "Value"
                FROM stories.passages WHERE story_id = {story.Id.Value} ORDER BY number
                """)
            .ToListAsync(Ct);

        firstSaved.IsError.Should().BeFalse();
        secondSaved.IsError.Should().BeFalse();
        rows.Should().Equal(
            $$"""1 {{first.Id.Value}} chapter [{"text": "The bell rang once.", "seam_after": "inline"}, {"text": "Then it was quiet.", "seam_after": "paragraph"}]""",
            $$"""2 {{ai.Id.Value}} section [{"text": "Years later, it rang again.", "seam_after": "chapter"}]""");
    }

    [Fact]
    public async Task Migrations_OnEmptyDatabase_CreateIdColumnsAsUuid()
    {
        var types = await Db.Database
            .SqlQuery<string>($"""
                SELECT table_name || '.' || column_name || ' ' || data_type AS "Value"
                FROM information_schema.columns
                WHERE table_schema = 'stories' AND column_name IN ('id', 'story_id', 'user_id', 'writer_id')
                """)
            .ToListAsync(Ct);

        types.Should().BeEquivalentTo(
            "stories.id uuid",
            "writers.id uuid", "writers.story_id uuid", "writers.user_id uuid",
            "passages.id uuid", "passages.story_id uuid", "passages.writer_id uuid");
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
    }
}
