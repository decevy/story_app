using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.AiWriting.IntegrationTests.AiTurns;

/// <summary>Each test starts its own host against its own empty database, with a configuration of its own.</summary>
public sealed class StartupTests
{
    [Fact]
    public async Task Start_WithoutModel_FailsNamingTheSetting()
    {
        await using var host = new HostWithoutModel();

        var start = async () => await host.InitializeAsync();

        (await start.Should().ThrowAsync<OptionsValidationException>())
            .Which.Message.Should().Contain("AiWriting:Model");
    }

    private sealed class HostWithoutModel : HostFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            // Also over a model a developer set in user secrets.
            builder.UseSetting("AiWriting:Model", null);
        }
    }
}
