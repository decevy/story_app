using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;

namespace StoryApp.Modules.AiWriting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAiWritingInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<AiWritingOptions>()
            .BindConfiguration(AiWritingOptions.Section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // One client for the whole application, made the first time the AI writer takes a turn.
        services.AddSingleton<IChatClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<AiWritingOptions>>().Value;
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                throw new InvalidOperationException(
                    "Set AiWriting:ApiKey to the OpenRouter API key, in user secrets or the environment (see the README).");
            }

            var client = new ChatClient(
                options.Model, new ApiKeyCredential(options.ApiKey), new OpenAIClientOptions { Endpoint = options.Endpoint });
            return client.AsIChatClient();
        });

        return services;
    }
}
