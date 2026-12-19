using Microsoft.Extensions.AI;
using StoryApp.Testing;

namespace StoryApp.Modules.AiWriting.IntegrationTests;

/// <summary>The host with a model that always gives <see cref="Answer"/>, so the AI writer takes every turn it gets.</summary>
public sealed class AiWritingHostFactory : HostFactory
{
    /// <summary>What the model answers, as an LLM would: paragraphs separated by blank lines.</summary>
    public const string Answer = "Footsteps sounded on the stairs.\n\nThe keeper did not turn around.";

    public FakeChatClient Model { get; } = new(Answer);

    protected override IChatClient? ChatClient => Model;
}
