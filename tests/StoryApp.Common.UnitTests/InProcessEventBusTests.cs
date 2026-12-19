using System.Threading.Channels;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StoryApp.Common.Application;
using StoryApp.Common.Infrastructure.Events;
using Xunit;

namespace StoryApp.Common.UnitTests;

public sealed class InProcessEventBusTests : IAsyncDisposable
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(5);

    private readonly ServiceProvider _services;
    private readonly IEventBus _bus;

    public InProcessEventBusTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInProcessEventBus();
        services.AddSingleton<Received>();
        services.AddScoped<IIntegrationEventHandler<Rang>, RecordingHandler>();
        services.AddScoped<IIntegrationEventHandler<Cracked>, UncreatableHandler>();
        _services = services.BuildServiceProvider();
        _bus = _services.GetRequiredService<IEventBus>();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PublishAsync_EventWithAHandler_ReachesTheHandler()
    {
        await StartAsync();

        await _bus.PublishAsync(new Rang("bell"), Ct);

        (await NextReceivedAsync()).Should().Be(new Rang("bell"));
    }

    [Fact]
    public async Task PublishAsync_AfterAHandlerFailed_DeliversTheNextEvent()
    {
        await StartAsync();

        await _bus.PublishAsync(new Rang(RecordingHandler.FailOn), Ct);
        await _bus.PublishAsync(new Rang("bell"), Ct);

        (await NextReceivedAsync()).Should().Be(new Rang("bell"));
    }

    [Fact]
    public async Task PublishAsync_AfterAHandlerCouldNotBeCreated_DeliversTheNextEvent()
    {
        await StartAsync();

        await _bus.PublishAsync(new Cracked(), Ct);
        await _bus.PublishAsync(new Rang("bell"), Ct);

        (await NextReceivedAsync()).Should().Be(new Rang("bell"));
    }

    private async Task StartAsync()
    {
        foreach (var hostedService in _services.GetServices<IHostedService>())
        {
            await hostedService.StartAsync(Ct);
        }
    }

    private async Task<Rang> NextReceivedAsync() =>
        await _services.GetRequiredService<Received>().Events.Reader.ReadAsync(Ct).AsTask().WaitAsync(s_timeout, Ct);

    public async ValueTask DisposeAsync()
    {
        foreach (var hostedService in _services.GetServices<IHostedService>())
        {
            await hostedService.StopAsync(CancellationToken.None);
        }

        await _services.DisposeAsync();
    }

    private sealed record Rang(string Bell);

    private sealed record Cracked;

    private sealed class Received
    {
        public Channel<Rang> Events { get; } = Channel.CreateUnbounded<Rang>();
    }

    private sealed class RecordingHandler(Received received) : IIntegrationEventHandler<Rang>
    {
        public const string FailOn = "cracked";

        public async Task HandleAsync(Rang integrationEvent, CancellationToken cancellationToken)
        {
            if (integrationEvent.Bell == FailOn)
            {
                throw new InvalidOperationException("The bell is cracked.");
            }

            await received.Events.Writer.WriteAsync(integrationEvent, cancellationToken);
        }
    }

    private sealed class UncreatableHandler : IIntegrationEventHandler<Cracked>
    {
        public UncreatableHandler() => throw new InvalidOperationException("The handler cannot be made.");

        public Task HandleAsync(Cracked integrationEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
