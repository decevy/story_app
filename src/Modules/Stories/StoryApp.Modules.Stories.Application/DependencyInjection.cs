using Microsoft.Extensions.DependencyInjection;

namespace StoryApp.Modules.Stories.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddStoriesApplication(this IServiceCollection services)
    {
        services.AddScoped<StoryService>();
        return services;
    }
}
