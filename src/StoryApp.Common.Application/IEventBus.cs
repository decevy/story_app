namespace StoryApp.Common.Application;

/// <summary>
/// Announces to other modules what happened in a module, after it was saved (ADR-0003). Publishing does not wait for
/// the handlers: they run later, each on its own, so the request that published never waits for them or fails with them.
/// </summary>
public interface IEventBus
{
    /// <summary>Hands <paramref name="integrationEvent"/> to the bus, which delivers it to every handler of its type.</summary>
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : class;
}
