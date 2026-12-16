using Microsoft.Extensions.DependencyInjection;

namespace StoryApp.Modules.Stories.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddStoriesApi(this IServiceCollection services)
    {
        services.AddValidation();
        return services;
    }
}
