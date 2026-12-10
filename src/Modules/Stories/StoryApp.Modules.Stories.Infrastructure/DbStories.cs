using Microsoft.EntityFrameworkCore;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

internal sealed class DbStories(StoriesModuleDbContext db) : IStories
{
    public async Task AddAsync(Story story, CancellationToken cancellationToken)
    {
        db.Stories.Add(story);
        foreach (var (position, writer) in story.Writers.Index())
        {
            db.Entry(writer).Property(StoriesModuleDbContext.WriterPosition).CurrentValue = position;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<Story?> FindAsync(StoryId id, CancellationToken cancellationToken) => db.Stories
        .Include(story => story.Writers.OrderBy(writer => EF.Property<int>(writer, StoriesModuleDbContext.WriterPosition)))
        .SingleOrDefaultAsync(story => story.Id == id, cancellationToken);
}
