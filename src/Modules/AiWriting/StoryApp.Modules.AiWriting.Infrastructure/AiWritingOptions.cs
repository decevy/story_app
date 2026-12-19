using System.ComponentModel.DataAnnotations;

namespace StoryApp.Modules.AiWriting.Infrastructure;

/// <summary>Settings for the model behind the AI writer, from the configuration section <see cref="Section"/>.</summary>
internal sealed class AiWritingOptions
{
    public const string Section = "AiWriting";

    /// <summary>
    /// The model the AI writer uses, as OpenRouter names it. There is no default: the owner chooses it deliberately.
    /// </summary>
    [Required(ErrorMessage = "Set AiWriting:Model to the OpenRouter model the AI writer uses (see the README).")]
    public string Model { get; init; } = "";

    /// <summary>The OpenAI-compatible endpoint the model is reached through.</summary>
    [Required]
    public Uri? Endpoint { get; init; }

    /// <summary>The provider's API key: a secret, so only from user secrets or the environment, never from appsettings.</summary>
    public string? ApiKey { get; init; }
}
