using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Domain;

namespace StoryApp.Modules.Stories.Infrastructure;

internal sealed class DbStories(StoriesModuleDbContext db) : IStories
{
    public async Task AddAsync(Story story, CancellationToken cancellationToken)
    {
        db.Stories.Add(story);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<Story?> FindAsync(StoryId id, CancellationToken cancellationToken) => db.Stories
        .Include(story => story.Writers.OrderBy(writer => writer.Position))
        .SingleOrDefaultAsync(story => story.Id == id, cancellationToken);

    public async Task<ErrorOr<Success>> AddPassageAsync(Story story, Passage passage, CancellationToken cancellationToken)
    {
        // The story's new count and last seam are saved because the context tracks it since FindAsync.
        if (db.Entry(story).State == EntityState.Detached)
        {
            throw new InvalidOperationException("The story must be loaded with FindAsync on this repository before writing to it.");
        }

        // The story id is set before the passage is added: an unset id cannot be compared while EF tracks it.
        var entry = db.Entry(passage);
        entry.Property(StoriesModuleDbContext.PassageStoryId).CurrentValue = story.Id;
        entry.State = EntityState.Added;
        try
        {
            // One SaveChanges is one transaction: the story is only updated if the passage is stored.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: StoriesModuleDbContext.PassageNumberIndex,
        })
        {
            // Another save from the same loaded story was first and nothing was saved. The story in memory is now behind,
            // so it is no longer tracked: writing to it again needs a fresh FindAsync.
            entry.State = EntityState.Detached;
            db.Entry(story).State = EntityState.Detached;
            return StoriesErrors.PassageAlreadyWritten;
        }

        return Result.Success;
    }
}
