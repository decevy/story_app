using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.AiWriting.IntegrationTests.AiTurns;

/// <summary>
/// The AI writer against the real provider, with the model and API key the host reads from user secrets or the
/// environment. It costs money and needs a key, so CI leaves it out by its trait, and without a key it is skipped.
/// It starts a host of its own, because the project's shared host has a fake model.
/// </summary>
[Trait("Category", "Smoke")]
public sealed class RealProviderSmokeTests
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(60);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WritePassage_WithTheRealProvider_AiWritesTheNextPassage()
    {
        var settings = new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();
        Assert.SkipWhen(string.IsNullOrWhiteSpace(settings["AiWriting:ApiKey"]), "No AiWriting:ApiKey in user secrets or the environment.");

        await using var host = new RealProviderHost();
        await host.InitializeAsync();
        var client = await host.CreateSignedInClientAsync(Ct);
        var story = await client.StartStoryAsync(Ct);

        await client.WritePassageAsync(
            story.Id, new { segments = new[] { new { text = "The lamp at the top of the lighthouse went out at midnight.", seamAfter = "paragraph" } } }, Ct);
        var read = await client.WaitForPassagesAsync(story.Id, 2, s_timeout, Ct);

        read.IsYourTurn.Should().BeTrue();
        read.Passages[1].Segments.Should().NotBeEmpty();
        read.Passages[1].Segments.Should().AllSatisfy(s => s.Text.Should().NotBeNullOrWhiteSpace());
    }

    private sealed class RealProviderHost : HostFactory
    {
        protected override IChatClient? ChatClient => null;
    }
}
