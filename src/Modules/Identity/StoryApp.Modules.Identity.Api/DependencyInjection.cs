using Microsoft.Extensions.DependencyInjection;

namespace StoryApp.Modules.Identity.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApi(this IServiceCollection services)
    {
        services.AddValidation();
        return services;
    }
}
