using System.Data.Common;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Infrastructure;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests;

public sealed class StoriesQueriesTests(HostFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetForUser_PassageSavedWhileReading_LeavesItOutOfPassagesAndTurnAlike()
    {
        var first = Writer.ForUser(NewUserId());
        var second = Writer.ForUser(NewUserId());
        var story = Story.Create("The Clockmaker's Daughter", [first, second]);
        await AddInOwnScopeAsync(story);
        await WritePassageInOwnScopeAsync(story.Id, first.Id, new Segment("The clocks stopped at noon.", Seam.Paragraph));

        // The second writer saves passage 2 right after the first query of the read, which found it the second
        // writer's turn: the passages, read later, must not show passage 2 either.
        var interceptor = new AfterFirstQuery(() =>
            WritePassageInOwnScopeAsync(story.Id, second.Id, new Segment("Nobody wound them again.", Seam.Paragraph)));
        await using var scope = factory.Services.CreateAsyncScope();
        var options = new DbContextOptionsBuilder<StoriesModuleDbContext>(
                scope.ServiceProvider.GetRequiredService<DbContextOptions<StoriesModuleDbContext>>())
            .AddInterceptors(interceptor)
            .Options;
        await using var db = new StoriesModuleDbContext(options);

        var read = await new DbStoriesQueries(db).GetForUserAsync(first.UserId!.Value, story.Id, Ct);

        interceptor.HasRun.Should().BeTrue();
        read.IsError.Should().BeFalse();
        read.Value.IsYourTurn.Should().BeFalse();
        read.Value.Passages.Select(p => p.Number).Should().Equal(1);
        (await CountPassagesInOwnScopeAsync(story.Id)).Should().Be(2);
    }

    private static UserId NewUserId() => UserId.From(Guid.CreateVersion7());

    /// <summary>Saves the story as one request would: in a scope of its own.</summary>
    private async Task AddInOwnScopeAsync(Story story)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IStories>().AddAsync(story, Ct);
    }

    /// <summary>Loads the story, writes a passage and saves both, as one request would: in a scope of its own.</summary>
    private async Task WritePassageInOwnScopeAsync(StoryId storyId, WriterId writerId, params Segment[] segments)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var stories = scope.ServiceProvider.GetRequiredService<IStories>();
        var story = await stories.FindAsync(storyId, Ct) ?? throw new InvalidOperationException("The story was not saved.");
        var saved = await stories.AddPassageAsync(story, story.WritePassage(writerId, null, segments), Ct);
        saved.IsError.Should().BeFalse();
    }

    /// <summary>Counts the story's stored passages, so the test knows the write in between really happened.</summary>
    private async Task<int> CountPassagesInOwnScopeAsync(StoryId storyId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StoriesModuleDbContext>();
        return await db.Passages.CountAsync(p => p.StoryId == storyId, Ct);
    }

    /// <summary>Runs <paramref name="between"/> once, after the first query of the context has run.</summary>
    private sealed class AfterFirstQuery(Func<Task> between) : DbCommandInterceptor
    {
        public bool HasRun { get; private set; }

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (!HasRun)
            {
                HasRun = true;
                await between();
            }

            return result;
        }
    }
}
