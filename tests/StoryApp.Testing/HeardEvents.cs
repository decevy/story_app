using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Common.Application;

namespace StoryApp.Testing;

/// <summary>
/// Every integration event the host's bus delivered, heard by a handler of every event type, as another module would
/// hear it. Tests share the host, so each looks for the event of its own story.
/// </summary>
public sealed class HeardEvents
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan s_pollInterval = TimeSpan.FromMilliseconds(50);

    private readonly ConcurrentQueue<object> _events = new();

    /// <summary>The first <typeparamref name="TEvent"/> that matches, waiting for it to be delivered if need be.</summary>
    /// <exception cref="TimeoutException">No such event was delivered within ten seconds.</exception>
    public async Task<TEvent> FirstAsync<TEvent>(Func<TEvent, bool> match, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(s_timeout);
        while (true)
        {
            var heard = _events.OfType<TEvent>().FirstOrDefault(match);
            if (heard is not null)
            {
                return heard;
            }

            try
            {
                await Task.Delay(s_pollInterval, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"No matching {typeof(TEvent).Name} was delivered within {s_timeout.TotalSeconds}s.");
            }
        }
    }

    internal static void AddTo(IServiceCollection services)
    {
        services.AddSingleton<HeardEvents>();
        services.AddScoped(typeof(IIntegrationEventHandler<>), typeof(Handler<>));
    }

    private sealed class Handler<TEvent>(HeardEvents heard) : IIntegrationEventHandler<TEvent>
        where TEvent : class
    {
        public Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken)
        {
            heard._events.Enqueue(integrationEvent);
            return Task.CompletedTask;
        }
    }
}
