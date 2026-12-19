using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Infrastructure;
using StoryApp.Modules.Stories.PublicApi;
using StoryApp.Testing;
using Xunit;
using DomainSeam = StoryApp.Modules.Stories.Domain.Seam;
using PublicSeam = StoryApp.Modules.Stories.PublicApi.Seam;

namespace StoryApp.Modules.Stories.IntegrationTests;

/// <summary>What other modules get from Stories, each call in a scope of its own as one job would.</summary>
public sealed class StoriesPublicApiTests(HostFactory factory)
{
    private static readonly AiPassage s_aiPassage = new(null, [new StorySegment("Footsteps on the stairs.", PublicSeam.Paragraph)]);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetContext_SeveralPassages_IsOneTextWithTheSeamsBetweenPassages()
    {
        var first = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
        var second = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
        var story = Story.Create("The Night Ferry", [first, second]);
        await AddInOwnScopeAsync(story);
        await WritePassageInOwnScopeAsync(story.Id, first.Id, null,
            new Segment("The ferry left", DomainSeam.Inline), new Segment("at midnight.", DomainSeam.Paragraph));
        await WritePassageInOwnScopeAsync(story.Id, second.Id, DomainSeam.Section, new Segment("Nobody had a ticket.", DomainSeam.Inline));

        var context = await InOwnScopeAsync(api => api.GetContextAsync(story.Id.Value, Ct));

        context.Should().BeEquivalentTo(new StoryContext("The Night Ferry", 2, [
            new StorySegment("The ferry left", PublicSeam.Inline),
            new StorySegment("at midnight.", PublicSeam.Section),
            new StorySegment("Nobody had a ticket.", PublicSeam.Inline),
        ]), options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task GetContext_UnknownStory_IsNull()
    {
        var context = await InOwnScopeAsync(api => api.GetContextAsync(Guid.CreateVersion7(), Ct));

        context.Should().BeNull();
    }

    [Fact]
    public async Task WriteAsAiWriter_ItsTurn_WritesThePassageAsTheAiWriter()
    {
        var human = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
        var ai = Writer.ForAi();
        var story = Story.Create("Two Doors", [human, ai]);
        await AddInOwnScopeAsync(story);
        await WritePassageInOwnScopeAsync(story.Id, human.Id, null, new Segment("She opened the door", DomainSeam.Inline));

        await InOwnScopeAsync(api => api.WriteAsAiWriterAsync(story.Id.Value, 2, s_aiPassage, Ct));

        var passages = await PassagesInOwnScopeAsync(story.Id);
        passages.Should().Equal((1, human.Id, DomainSeam.Chapter), (2, ai.Id, DomainSeam.Inline));
    }

    [Fact]
    public async Task WriteAsAiWriter_NumberAlreadyWritten_WritesNothing()
    {
        var human = Writer.ForUser(UserId.From(Guid.CreateVersion7()));
        var story = Story.Create("Two Doors", [human, Writer.ForAi()]);
        await AddInOwnScopeAsync(story);
        await WritePassageInOwnScopeAsync(story.Id, human.Id, null, new Segment("She opened the door.", DomainSeam.Paragraph));
        await InOwnScopeAsync(api => api.WriteAsAiWriterAsync(story.Id.Value, 2, s_aiPassage, Ct));

        // A second job for the same turn, now that the human writer is next.
        await InOwnScopeAsync(api => api.WriteAsAiWriterAsync(story.Id.Value, 2, s_aiPassage, Ct));

        (await PassagesInOwnScopeAsync(story.Id)).Select(p => p.Number).Should().Equal(1, 2);
    }

    [Fact]
    public async Task WriteAsAiWriter_NotTheAiWritersTurn_WritesNothing()
    {
        var story = Story.Create("Two Doors", [Writer.ForUser(UserId.From(Guid.CreateVersion7())), Writer.ForAi()]);
        await AddInOwnScopeAsync(story);

        await InOwnScopeAsync(api => api.WriteAsAiWriterAsync(story.Id.Value, 1, s_aiPassage, Ct));

        (await PassagesInOwnScopeAsync(story.Id)).Should().BeEmpty();
    }

    private async Task<T> InOwnScopeAsync<T>(Func<IStoriesPublicApi, Task<T>> call)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<IStoriesPublicApi>());
    }

    private async Task InOwnScopeAsync(Func<IStoriesPublicApi, Task> call)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await call(scope.ServiceProvider.GetRequiredService<IStoriesPublicApi>());
    }

    private async Task AddInOwnScopeAsync(Story story)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IStories>().AddAsync(story, Ct);
    }

    private async Task WritePassageInOwnScopeAsync(StoryId storyId, WriterId writerId, DomainSeam? seamBefore, params Segment[] segments)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var stories = scope.ServiceProvider.GetRequiredService<IStories>();
        var story = await stories.FindAsync(storyId, Ct) ?? throw new InvalidOperationException("The story was not saved.");
        var saved = await stories.AddPassageAsync(story, story.WritePassage(writerId, seamBefore, segments), Ct);
        saved.IsError.Should().BeFalse();
    }

    /// <summary>The story's stored passages: number, writer and seam before, read straight from the database.</summary>
    private async Task<List<(int Number, WriterId WriterId, DomainSeam SeamBefore)>> PassagesInOwnScopeAsync(StoryId storyId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StoriesModuleDbContext>();
        var rows = await db.Passages.AsNoTracking()
            .Where(p => p.StoryId == storyId)
            .OrderBy(p => p.Number)
            .Select(p => new { p.Number, p.WriterId, p.SeamBefore })
            .ToListAsync(Ct);
        return [.. rows.Select(r => (r.Number, r.WriterId, r.SeamBefore))];
    }
}
