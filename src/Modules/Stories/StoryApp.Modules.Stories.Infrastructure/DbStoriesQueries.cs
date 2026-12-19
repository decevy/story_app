using System.Data;
using System.Linq.Expressions;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

internal sealed class DbStoriesQueries(StoriesModuleDbContext db) : IStoriesQueries
{
    public async Task<IReadOnlyList<StorySummary>> ListForUserAsync(UserId userId, CancellationToken cancellationToken) =>
        await StoriesOf(userId)
            // A StoryId is a UUIDv7, whose first bits are the time it was made, and PostgreSQL compares uuids byte by
            // byte: so the highest id is the newest story. Two stories started in the same millisecond may swap places.
            .OrderByDescending(story => story.Id)
            .Select(SummaryFor(userId))
            .ToListAsync(cancellationToken);

    public async Task<ErrorOr<StoryDetail>> GetForUserAsync(UserId userId, StoryId storyId, CancellationToken cancellationToken)
    {
        // Three queries, one answer: under RepeatableRead PostgreSQL gives them all the snapshot of the first, so a
        // passage saved in between is either in the passages and in IsYourTurn, or in neither. Nothing is locked, and
        // a transaction that only reads never fails to serialize; disposing it rolls back, which changes nothing.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);

        var story = await StoriesOf(userId)
            .Where(story => story.Id == storyId)
            .Select(SummaryFor(userId))
            .SingleOrDefaultAsync(cancellationToken);
        if (story is null)
        {
            return StoriesErrors.StoryNotFound;
        }

        // Writers belong to the Story aggregate, so the context has no Writers property; Set<Writer>() reads them
        // straight from their table, without joining stories.
        var writers = await db.Set<Writer>()
            .AsNoTracking()
            .Where(writer => writer.StoryId == storyId)
            .OrderBy(writer => writer.Position)
            .Select(writer => new WriterDetail(writer.Id, writer.Kind, writer.UserId == userId))
            .ToListAsync(cancellationToken);

        var passages = await db.Passages
            .AsNoTracking()
            .Where(passage => passage.StoryId == storyId)
            .OrderBy(passage => passage.Number)
            .Select(passage => new PassageDetail(
                passage.Number,
                passage.WriterId,
                passage.SeamBefore,
                // Segments is not mapped: the list behind it is, under the field's name.
                EF.Property<List<Segment>>(passage, StoriesModuleDbContext.PassageSegmentsField)))
            .ToListAsync(cancellationToken);

        return new StoryDetail(story.Id, story.Title, story.IsYourTurn, writers, passages);
    }

    public async Task<StoryText?> GetTextAsync(StoryId storyId, CancellationToken cancellationToken)
    {
        var story = await db.Stories
            .AsNoTracking()
            .Where(story => story.Id == storyId)
            .Select(story => new { story.Title })
            .SingleOrDefaultAsync(cancellationToken);
        if (story is null)
        {
            return null;
        }

        var passages = await db.Passages
            .AsNoTracking()
            .Where(passage => passage.StoryId == storyId)
            .OrderBy(passage => passage.Number)
            .Select(passage => new PassageText(
                passage.SeamBefore,
                EF.Property<List<Segment>>(passage, StoriesModuleDbContext.PassageSegmentsField)))
            .ToListAsync(cancellationToken);

        return new StoryText(story.Title, passages);
    }

    // A story the user does not write in is left out like one that does not exist, so both are not found.
    private IQueryable<Story> StoriesOf(UserId userId) => db.Stories
        .AsNoTracking()
        .Where(story => story.Writers.Any(writer => writer.UserId == userId));

    private static Expression<Func<Story, StorySummary>> SummaryFor(UserId userId) => story => new StorySummary(
        story.Id,
        story.Title,
        // The same rule as Story.CurrentWriter, in SQL: the writer at position PassageCount mod the writer count.
        story.Writers.Any(writer => writer.UserId == userId && writer.Position == story.PassageCount % story.Writers.Count));
}
