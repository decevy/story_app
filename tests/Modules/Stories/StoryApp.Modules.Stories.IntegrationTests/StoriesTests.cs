using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;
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
    public async Task Find_WithUnknownId_ReturnsNull()
    {
        var found = await FindInOwnScopeAsync(StoryId.New());

        found.Should().BeNull();
    }

    private static UserId NewUserId() => UserId.From(Guid.CreateVersion7());

    /// <summary>Saves the story as one request would: in a scope of its own.</summary>
    private async Task AddInOwnScopeAsync(Story story)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IStories>().AddAsync(story, Ct);
    }

    /// <summary>Loads the story in a fresh scope, so it comes from the database and not from a tracked copy.</summary>
    private async Task<Story?> FindInOwnScopeAsync(StoryId id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IStories>().FindAsync(id, Ct);
    }
}
