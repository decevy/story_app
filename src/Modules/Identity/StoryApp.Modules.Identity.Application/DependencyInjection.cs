using Microsoft.Extensions.DependencyInjection;

namespace StoryApp.Modules.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();

        return services;
    }
}
