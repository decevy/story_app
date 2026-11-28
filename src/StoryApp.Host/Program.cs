var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

// TODO: register each module's services here, one call per module.
// Hint: an extension per module in its Api project, e.g.
//   builder.Services.AddStoriesModule(builder.Configuration);
// (signature: IServiceCollection AddXModule(this IServiceCollection, IConfiguration)).

var app = builder.Build();

app.MapHealthChecks("/health");

// TODO: map each module's endpoints here, one call per module.
// Hint: the counterpart of AddXModule, e.g.
//   app.MapStoriesEndpoints();
// (signature: IEndpointRouteBuilder MapXEndpoints(this IEndpointRouteBuilder)).

app.Run();
