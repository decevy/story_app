using AwesomeAssertions;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Domain;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Infrastructure;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests;

public sealed class StoriesTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Find_AfterAdd_ReturnsTheStoryWithItsWritersInTurnOrder()
    {
        var human = Writer.ForUser(NewUserId());
        var ai = Writer.ForAi();
        var story = Story.Create("The Lighthouse Keeper", [human, ai]);

        await AddInOwnScopeAsync(story);
        var found = await FindInOwnScopeAsync(story.Id);

        found.Should().NotBeNull();
        found.Id.Should().Be(story.Id);
        found.Title.Should().Be("The Lighthouse Keeper");
        found.Writers.Select(w => (w.Id, w.Kind, w.UserId)).Should().Equal(
            (human.Id, WriterKind.Human, human.UserId),
            (ai.Id, WriterKind.Ai, null));
    }

    [Fact]
    public async Task Find_AfterAddWithSeveralHumans_KeepsTheTurnOrder()
    {
        // Created out of turn order, so the ids (UUIDv7, time-ordered) sort differently from the turns.
        var third = Writer.ForUser(NewUserId());
        var first = Writer.ForUser(NewUserId());
        var second = Writer.ForUser(NewUserId());
        var story = Story.Create("Salt and Iron", [first, second, third]);

        await AddInOwnScopeAsync(story);
        var found = await FindInOwnScopeAsync(story.Id);

        found.Should().NotBeNull();
        found.Writers.Select(w => w.Id).Should().Equal(first.Id, second.Id, third.Id);
    }

    [Fact]
    public async Task WritePassage_AfterReloadingAStoryThatEndedAChapter_MustOpenANewChapter()
    {
        var first = Writer.ForUser(NewUserId());
        var second = Writer.ForUser(NewUserId());
        var story = Story.Create("Winter Letters", [first, second]);
        await AddInOwnScopeAsync(story);
        await WritePassageInOwnScopeAsync(story.Id, first.Id, null, new Segment("And so the first winter ended.", Seam.Chapter));

        var found = await FindInOwnScopeAsync(story.Id);

        found.Should().NotBeNull();
        var writeParagraph = () => found.WritePassage(second.Id, Seam.Paragraph, [new Segment("Spring came late.", Seam.Inline)]);
        writeParagraph.Should().Throw<DomainException>().Where(e => e.Code == "stories.chapter_ending_overridden");
    }

    [Fact]
    public async Task AddPassage_TwiceFromTheSameLoadedStory_ReturnsConflictAndKeepsTheFirst()
    {
        var human = Writer.ForUser(NewUserId());
        var story = Story.Create("Two Doors", [human, Writer.ForAi()]);
        await AddInOwnScopeAsync(story);

        // Two requests that both loaded the story before either saved, like a writer sending twice at once.
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();
        var firstStories = firstScope.ServiceProvider.GetRequiredService<IStories>();
        var secondStories = secondScope.ServiceProvider.GetRequiredService<IStories>();
        var firstLoaded = await firstStories.FindAsync(story.Id, Ct) ?? throw new InvalidOperationException("The story was not saved.");
        var secondLoaded = await secondStories.FindAsync(story.Id, Ct) ?? throw new InvalidOperationException("The story was not saved.");

        var first = await firstStories.AddPassageAsync(
            firstLoaded, firstLoaded.WritePassage(human.Id, null, [new Segment("She opened the left door.", Seam.Paragraph)]), Ct);
        var second = await secondStories.AddPassageAsync(
            secondLoaded, secondLoaded.WritePassage(human.Id, null, [new Segment("She opened the right door.", Seam.Chapter)]), Ct);

        first.IsError.Should().BeFalse();
        second.IsError.Should().BeTrue();
        second.FirstError.Type.Should().Be(ErrorType.Conflict);
        second.FirstError.Code.Should().Be("stories.passage_already_written");
        (await CountPassagesInOwnScopeAsync(story.Id)).Should().Be(1);
        var found = await FindInOwnScopeAsync(story.Id);
        found.Should().NotBeNull();
        found.PassageCount.Should().Be(1);
        found.SeamAfterLastPassage.Should().Be(Seam.Paragraph);
    }

    [Fact]
    public async Task Find_WithUnknownId_ReturnsNull()
    {
        var found = await FindInOwnScopeAsync(StoryId.New());

        found.Should().BeNull();
    }

    [Fact]
    public async Task Find_AfterAddPassages_ReturnsTheStoryAtTheNextTurn()
    {
        var first = Writer.ForUser(NewUserId());
        var second = Writer.ForUser(NewUserId());
        var ai = Writer.ForAi();
        var story = Story.Create("The Night Ferry", [first, second, ai]);
        await AddInOwnScopeAsync(story);

        await WritePassageInOwnScopeAsync(story.Id, first.Id, null, new Segment("The ferry left at midnight.", Seam.Paragraph));
        await WritePassageInOwnScopeAsync(story.Id, second.Id, null, new Segment("Nobody had bought a ticket.", Seam.Section));
        var found = await FindInOwnScopeAsync(story.Id);

        found.Should().NotBeNull();
        found.PassageCount.Should().Be(2);
        found.SeamAfterLastPassage.Should().Be(Seam.Section);
        found.CurrentWriter.Id.Should().Be(ai.Id);
    }

    private static UserId NewUserId() => UserId.From(Guid.CreateVersion7());

    /// <summary>Saves the story as one request would: in a scope of its own.</summary>
    private async Task AddInOwnScopeAsync(Story story)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IStories>().AddAsync(story, Ct);
    }

    /// <summary>Loads the story, writes a passage and saves both, as one request would: in a scope of its own.</summary>
    private async Task WritePassageInOwnScopeAsync(
        StoryId storyId, WriterId writerId, Seam? seamBefore, params Segment[] segments)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var stories = scope.ServiceProvider.GetRequiredService<IStories>();
        var story = await stories.FindAsync(storyId, Ct) ?? throw new InvalidOperationException("The story was not saved.");
        var passage = story.WritePassage(writerId, seamBefore, segments);
        var saved = await stories.AddPassageAsync(story, passage, Ct);
        saved.IsError.Should().BeFalse();
    }

    /// <summary>Counts the story's stored passages; the repository never loads passages, so this asks the database.</summary>
    private async Task<int> CountPassagesInOwnScopeAsync(StoryId storyId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StoriesModuleDbContext>();
        return await db.Passages.CountAsync(p => p.StoryId == storyId, Ct);
    }

    /// <summary>Loads the story in a fresh scope, so it comes from the database and not from a tracked copy.</summary>
    private async Task<Story?> FindInOwnScopeAsync(StoryId id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IStories>().FindAsync(id, Ct);
    }
}
