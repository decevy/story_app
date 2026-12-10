using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using StoryApp.Testing;
using Xunit;

namespace StoryApp.Modules.Identity.IntegrationTests.Users;

public sealed class RegisterEndpointTests(HostFactory factory)
{
    private const string Password = "correct horse battery";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_WithValidInput_Returns201WithCleanedPenName()
    {
        var response = await RegisterAsync(Unique.Email(), "  Henrik   Solberg ", Password);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<RegisterBody>(TestContext.Current.CancellationToken);
        body!.Id.Should().NotBeEmpty();
        body.PenName.Should().Be("Henrik Solberg");
    }

    [Theory]
    [InlineData("not-an-email", "Eline van der Wardt", Password, "Email")]
    [InlineData("eline@test.local", "Eline 2", Password, "PenName")]
    [InlineData("eline@test.local", "  Ab  ", Password, "PenName")] // Too short once cleaned up.
    [InlineData("eline@test.local", "Eline van der Wardt", "short", "Password")]
    public async Task Register_WithInvalidField_Returns400NamingTheField(string email, string penName, string password, string field)
    {
        var response = await RegisterAsync(email, penName, password);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(TestContext.Current.CancellationToken);
        problem!.Errors.Should().ContainKey(field);
    }

    [Fact]
    public async Task Register_WithEmailAlreadyInUse_Returns409()
    {
        var email = Unique.Email();

        var response1 = await RegisterAsync(email, "J.R. Holloway", Password);
        response1.StatusCode.Should().Be(HttpStatusCode.Created);

        var response2 = await RegisterAsync(email, "C.A. Ashvale", Password);

        response2.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response2.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        problem!.Status.Should().Be(409);
        problem.Extensions["code"]!.ToString().Should().Be("identity.email_in_use");
    }

    private Task<HttpResponseMessage> RegisterAsync(string email, string penName, string password)
        => _client.PostAsJsonAsync("/api/auth/register", new { email, penName, password }, TestContext.Current.CancellationToken);

    private sealed record RegisterBody(Guid Id, string PenName);
}
