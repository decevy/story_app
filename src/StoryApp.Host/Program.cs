using System.Text.Json;
using System.Text.Json.Serialization;
using StoryApp.Common.Api;
using StoryApp.Common.Infrastructure;
using StoryApp.Common.Infrastructure.Events;
using StoryApp.Host;
using StoryApp.Modules.AiWriting.Application;
using StoryApp.Modules.AiWriting.Infrastructure;
using StoryApp.Modules.Identity.Api;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;
using StoryApp.Modules.Stories.Api;
using StoryApp.Modules.Stories.Application;
using StoryApp.Modules.Stories.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Every error answer is ProblemDetails (ADR-0011): invalid requests → 400 (each Api layer adds validation),
// expected outcomes → the status their endpoint returns, broken domain rules → 422, other exceptions → 500.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Enums go over the wire as snake_case text, like in the database: their names are the contract, never their numbers,
// so a number is rejected as a malformed request rather than read as whatever value it happens to be.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false)));

builder.Services.AddJwtAuthentication();

// Modules announce what happened through one bus (ADR-0003): in-process until a broker replaces it.
builder.Services.AddInProcessEventBus();

// Each module layer registers its own services; the host composes them.
builder.Services.AddIdentityApi();
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddStoriesApi();
builder.Services.AddStoriesApplication();
builder.Services.AddStoriesInfrastructure(builder.Configuration);
builder.Services.AddAiWritingApplication();
builder.Services.AddAiWritingInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

app.MapIdentityEndpoints();
app.MapStoriesEndpoints();

// Only on a developer's machine: anywhere else migrating is a deliberate step, never a side effect of starting.
if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateModuleDatabasesAsync();
}

await app.RunAsync();
