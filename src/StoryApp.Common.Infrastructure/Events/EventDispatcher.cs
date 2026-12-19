using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace StoryApp.Common.Infrastructure.Events;

/// <summary>
/// Takes events off <see cref="InProcessEventBus"/>'s queue one by one and delivers each in a scope of its own.
/// Whatever goes wrong with one event or one handler is logged and skipped: the event's other handlers and the events
/// after it are still delivered.
/// </summary>
internal sealed partial class EventDispatcher(InProcessEventBus bus, IServiceScopeFactory scopes, ILogger<EventDispatcher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var delivery in bus.Deliveries.ReadAllAsync(stoppingToken))
        {
            try
            {
                await DeliverAsync(delivery, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // Handlers that cannot even be created (a missing dependency) must not stop the events after this one.
                LogDeliveryFailed(exception, delivery.Event);
            }
        }
    }

    private async Task DeliverAsync(Delivery delivery, CancellationToken stoppingToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var handler in delivery.Handlers(scope.ServiceProvider))
        {
            try
            {
                await delivery.DeliverAsync(handler, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Whatever a handler throws, it must not keep the event from its other handlers.
                LogHandlerFailed(exception, handler.GetType().Name, delivery.Event);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Handler {Handler} failed on {Event}.")]
    private partial void LogHandlerFailed(Exception exception, string handler, object @event);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not deliver {Event}.")]
    private partial void LogDeliveryFailed(Exception exception, object @event);
}
