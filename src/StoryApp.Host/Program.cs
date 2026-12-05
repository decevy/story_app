using StoryApp.Host;
using StoryApp.Modules.Identity.Api;
using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Every error answer is ProblemDetails (ADR-0011): invalid requests → 400 (each Api layer adds validation),
// expected outcomes → the status their endpoint returns, exceptions → 500.
builder.Services.AddProblemDetails();

builder.Services.AddJwtAuthentication();

// Each module layer registers its own services; the host composes them (ADR-0013).
builder.Services.AddIdentityApi();
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();

app.MapIdentityEndpoints();

app.Run();
