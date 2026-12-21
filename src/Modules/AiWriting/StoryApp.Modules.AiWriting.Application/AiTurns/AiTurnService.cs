using Microsoft.Extensions.AI;
using StoryApp.Modules.AiWriting.Application.Notation;
using StoryApp.Modules.AiWriting.Application.Prompts;
using StoryApp.Modules.Stories.PublicApi;

namespace StoryApp.Modules.AiWriting.Application.AiTurns;

/// <summary>The AI writer's turns: it reads the story, asks the model for the next passage, and writes it.</summary>
public sealed class AiTurnService(IStoriesPublicApi stories, IChatClient model)
{
    /// <summary>
    /// Writes passage number <paramref name="passageNumber"/> of story <paramref name="storyId"/> as its AI writer.
    /// Nothing happens when the story is gone or that passage is already written.
    /// </summary>
    /// <exception cref="InvalidOperationException">The model's answer holds no text.</exception>
    public async Task TakeTurnAsync(Guid storyId, int passageNumber, CancellationToken cancellationToken)
    {
        var story = await stories.GetContextAsync(storyId, cancellationToken);
        if (story is null || story.PassageCount + 1 != passageNumber)
        {
            // Another job for this turn was first, so asking the model would only cost money.
            return;
        }

        var response = await model.GetResponseAsync(
            [new ChatMessage(ChatRole.System, WriterPrompt.Text), new ChatMessage(ChatRole.User, StoryNotation.FormatContext(story))],
            cancellationToken: cancellationToken);

        var passage = StoryNotation.ReadAnswer(response.Text, story.Segments[^1].SeamAfter)
            ?? throw new InvalidOperationException($"The model's answer for passage {passageNumber} of story {storyId} holds no text.");

        // Stories checks the turn again, so a job that lost the race in the meantime writes nothing.
        await stories.WriteAsAiWriterAsync(storyId, passageNumber, passage, cancellationToken);
    }
}
