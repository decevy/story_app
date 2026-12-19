using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Application;

namespace StoryApp.Common.Infrastructure.Events;

public static class EventBusRegistration
{
    /// <summary>Registers the in-process <see cref="IEventBus"/> and the background service that delivers its events.</summary>
    public static IServiceCollection AddInProcessEventBus(this IServiceCollection services)
    {
        services.AddSingleton<InProcessEventBus>();
        services.AddSingleton<IEventBus>(sp => sp.GetRequiredService<InProcessEventBus>());
        services.AddHostedService<EventDispatcher>();
        return services;
    }
}
