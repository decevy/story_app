using StoryApp.Modules.Identity.Application;
using StoryApp.Modules.Identity.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// Each module layer registers its own services; the host composes them (ADR-0013).
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);

var app = builder.Build();

app.MapHealthChecks("/health");

// TODO: map each module's endpoints here, one call per module.
// Hint: the counterpart of AddXModule, e.g.
//   app.MapStoriesEndpoints();
// (signature: IEndpointRouteBuilder MapXEndpoints(this IEndpointRouteBuilder)).

app.Run();
