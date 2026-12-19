using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Application;

namespace StoryApp.Common.Infrastructure.Events;

/// <summary>
/// One published event on its way to the handlers of its type. It keeps the event's type, which the queue of
/// <see cref="InProcessEventBus"/> cannot, so <see cref="EventDispatcher"/> can find the handlers.
/// </summary>
internal abstract record Delivery
{
    public abstract object Event { get; }

    /// <summary>The handlers of the event's type, resolved from <paramref name="services"/>.</summary>
    public abstract IEnumerable<object> Handlers(IServiceProvider services);

    public abstract Task DeliverAsync(object handler, CancellationToken cancellationToken);
}

internal sealed record Delivery<TEvent>(TEvent IntegrationEvent) : Delivery
    where TEvent : class
{
    public override object Event => IntegrationEvent;

    public override IEnumerable<object> Handlers(IServiceProvider services) =>
        services.GetServices<IIntegrationEventHandler<TEvent>>();

    public override Task DeliverAsync(object handler, CancellationToken cancellationToken) =>
        ((IIntegrationEventHandler<TEvent>)handler).HandleAsync(IntegrationEvent, cancellationToken);
}
