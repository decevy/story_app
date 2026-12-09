using StoryApp.Common.Infrastructure;
using StoryApp.Host;
using StoryApp.Modules.Identity.Api;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;
using StoryApp.Modules.Stories.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Every error answer is ProblemDetails (ADR-0011): invalid requests → 400 (each Api layer adds validation),
// expected outcomes → the status their endpoint returns, exceptions → 500.
builder.Services.AddProblemDetails();

builder.Services.AddJwtAuthentication();

// Each module layer registers its own services; the host composes them.
builder.Services.AddIdentityApi();
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddStoriesInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

app.MapIdentityEndpoints();

// Only on a developer's machine: anywhere else migrating is a deliberate step, never a side effect of starting.
if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateModuleDatabasesAsync();
}

await app.RunAsync();
