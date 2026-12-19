using System.Threading.Channels;
using StoryApp.Common.Application;

namespace StoryApp.Common.Infrastructure.Events;

/// <summary>
/// The <see cref="IEventBus"/> while every module runs in one process (ADR-0003): published events wait in a queue in
/// memory, and <see cref="EventDispatcher"/> hands them to their handlers in the background. Events still in the queue
/// are lost when the application stops; a broker with an outbox replaces this in M4.
/// </summary>
internal sealed class InProcessEventBus : IEventBus
{
    private readonly Channel<Delivery> _queue = Channel.CreateUnbounded<Delivery>(new UnboundedChannelOptions { SingleReader = true });

    internal ChannelReader<Delivery> Deliveries => _queue.Reader;

    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);
        return _queue.Writer.WriteAsync(new Delivery<TEvent>(integrationEvent), cancellationToken).AsTask();
    }
}
