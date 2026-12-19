using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.Stories.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddStoriesApplication(this IServiceCollection services)
    {
        services.AddScoped<StoryService>();
        services.AddScoped<IStoriesPublicApi, StoriesPublicApi>();
        return services;
    }
}
