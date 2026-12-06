using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StoryApp.Modules.Identity.Application.Accounts;
using StoryApp.Modules.Identity.Application.Sessions;

namespace StoryApp.Modules.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddScoped<AccountService>();
        services.AddScoped<SessionService>();

        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<SessionOptions>()
            .BindConfiguration(SessionOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
