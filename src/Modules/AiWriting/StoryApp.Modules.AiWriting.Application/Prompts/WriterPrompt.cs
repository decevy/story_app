namespace StoryApp.Modules.AiWriting.Application.Prompts;

/// <summary>The instructions the AI writer gets with every turn, from <c>writer.md</c> next to this file.</summary>
internal static class WriterPrompt
{
    private const string ResourceName = "StoryApp.Modules.AiWriting.Application.Prompts.writer.md";

    private static readonly Lazy<string> s_text = new(() =>
    {
        using var stream = typeof(WriterPrompt).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The prompt {ResourceName} is not embedded in the assembly.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    public static string Text => s_text.Value;
}
