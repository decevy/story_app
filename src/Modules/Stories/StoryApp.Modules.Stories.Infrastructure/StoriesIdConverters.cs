using StoryApp.Modules.Stories.Domain;
using Vogen;

namespace StoryApp.Modules.Stories.Infrastructure;

/// <summary>
/// Vogen generates an EF Core value converter for each id listed here, so Domain needs no EF Core.
/// <see cref="StoriesModuleDbContext"/> registers them all in <c>ConfigureConventions</c>.
/// </summary>
[EfCoreConverter<StoryId>]
[EfCoreConverter<WriterId>]
[EfCoreConverter<UserId>]
internal sealed partial class StoriesIdConverters;
