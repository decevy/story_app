using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

internal sealed class DbStoriesQueries(StoriesModuleDbContext db) : IStoriesQueries
{
    public async Task<IReadOnlyList<StorySummary>> ListForUserAsync(UserId userId, CancellationToken cancellationToken) =>
        await db.Stories
            .AsNoTracking()
            .Where(story => story.Writers.Any(writer => writer.UserId == userId))
            // A StoryId is a UUIDv7, whose first bits are the time it was made, and PostgreSQL compares uuids byte by
            // byte: so the highest id is the newest story. Two stories started in the same millisecond may swap places.
            .OrderByDescending(story => story.Id)
            .Select(story => new StorySummary(
                story.Id,
                story.Title,
                // The same rule as Story.CurrentWriter, in SQL: the writer at position PassageCount mod the writer count.
                story.Writers.Any(writer =>
                    writer.UserId == userId && writer.Position == story.PassageCount % story.Writers.Count)))
            .ToListAsync(cancellationToken);
}
