using System.Net;
using AwesomeAssertions;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Host.Tests;

public class HealthEndpointTests(HostFactory factory)
    : IClassFixture<HostFactory>
{
    [Fact]
    public async Task HealthEndpoint_WhenHostIsUp_Returns200()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
