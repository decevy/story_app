using StoryApp.Common.Application;
using StoryApp.Modules.Stories.IntegrationEvents;

namespace StoryApp.Modules.AiWriting.Application.AiTurns;

/// <summary>Starts the AI writer's turn as soon as a passage is written after which it is the AI writer's turn.</summary>
internal sealed class PassageWrittenHandler(AiTurnService turns) : IIntegrationEventHandler<PassageWritten>
{
    public Task HandleAsync(PassageWritten integrationEvent, CancellationToken cancellationToken) =>
        integrationEvent.NextWriterKind == WriterKind.Ai
            ? turns.TakeTurnAsync(integrationEvent.StoryId, integrationEvent.PassageNumber + 1, cancellationToken)
            : Task.CompletedTask;
}
