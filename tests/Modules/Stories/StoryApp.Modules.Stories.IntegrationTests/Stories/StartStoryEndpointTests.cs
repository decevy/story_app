using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StoryApp.Modules.Stories.Domain;
using StoryApp.Modules.Stories.Infrastructure;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Stories.IntegrationTests.Stories;

public sealed class StartStoryEndpointTests : IAsyncDisposable
{
    private readonly HostFactory _factory;
    private readonly AsyncServiceScope _checkScope;

    public StartStoryEndpointTests(HostFactory factory)
    {
        _factory = factory;
        _checkScope = factory.Services.CreateAsyncScope();

        Db = _checkScope.ServiceProvider.GetRequiredService<StoriesModuleDbContext>();
        Db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    /// <summary>For checking what was saved: its own DbContext without tracking, so a query always reads the database.</summary>
    private StoriesModuleDbContext Db { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartStory_WithTitle_Returns201WithTheStoryAndItsLocation()
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { title = "The Lighthouse Keeper" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var story = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        story!.Id.Should().NotBeEmpty();
        response.Headers.Location.Should().Be(new Uri($"/api/stories/{story.Id}", UriKind.Relative));
        story.Title.Should().Be("The Lighthouse Keeper");
        story.IsYourTurn.Should().BeTrue();
        story.Writers.Select(w => (w.Kind, w.IsYou)).Should().Equal(("human", true), ("ai", false));
        story.Writers.Should().AllSatisfy(w => w.Id.Should().NotBeEmpty());
        story.Passages.Should().BeEmpty();
    }

    [Fact]
    public async Task StartStory_WithTitle_SavesTheStory()
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { title = "Salt and Iron" }, Ct);

        var body = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        var id = StoryId.From(body!.Id);
        var saved = await Db.Stories.Include(s => s.Writers).SingleAsync(s => s.Id == id, Ct);
        saved.Title.Should().Be("Salt and Iron");
        saved.Writers.OrderBy(w => w.Position).Select(w => w.Kind).Should().Equal(WriterKind.Human, WriterKind.Ai);
    }

    [Fact]
    public async Task StartStory_TitleOf200Characters_Returns201()
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { title = new string('a', 200) }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task StartStory_MissingOrBlankTitle_Returns201WithoutTitle(string? title)
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { title }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var story = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        story!.Title.Should().BeNull();
    }

    [Fact]
    public async Task StartStory_EmptyBody_Returns201WithoutTitle()
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var story = await response.Content.ReadFromJsonAsync<StoryBody>(Ct);
        story!.Title.Should().BeNull();
    }

    [Fact]
    public async Task StartStory_TitleOf201Characters_Returns400()
    {
        var client = await _factory.CreateSignedInClientAsync(Ct);

        var response = await client.PostAsJsonAsync("/api/stories", new { title = new string('a', 201) }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
        problem!.Errors.Should().ContainKey("Title");
    }

    [Fact]
    public async Task StartStory_WithoutToken_Returns401()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/stories", new { title = "The Lighthouse Keeper" }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    public async ValueTask DisposeAsync()
    {
        await _checkScope.DisposeAsync();
    }

    private sealed record StoryBody(Guid Id, string? Title, bool IsYourTurn, WriterBody[] Writers, object[] Passages);

    private sealed record WriterBody(Guid Id, string Kind, bool IsYou);
}
