namespace StoryApp.Common.Application;

/// <summary>
/// Reacts to an event another module published through <see cref="IEventBus"/>. Each event is handled in a scope of its
/// own, so a handler may depend on scoped services such as a module's DbContext.
/// </summary>
public interface IIntegrationEventHandler<in TEvent>
    where TEvent : class
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
