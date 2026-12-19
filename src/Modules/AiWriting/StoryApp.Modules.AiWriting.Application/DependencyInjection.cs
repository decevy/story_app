using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Application;
using StoryApp.Modules.AiWriting.Application.AiTurns;
using StoryApp.Modules.Stories.IntegrationEvents;

namespace StoryApp.Modules.AiWriting.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAiWritingApplication(this IServiceCollection services)
    {
        services.AddScoped<AiTurnService>();
        services.AddScoped<IIntegrationEventHandler<PassageWritten>, PassageWrittenHandler>();
        return services;
    }
}
