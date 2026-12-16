using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Infrastructure;
using StoryApp.Modules.Stories.Application;

namespace StoryApp.Modules.Stories.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddStoriesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<StoriesModuleDbContext>(configuration, StoriesModuleDbContext.Schema);

        services.AddScoped<IStories, DbStories>();
        services.AddScoped<IStoriesQueries, DbStoriesQueries>();

        return services;
    }
}
