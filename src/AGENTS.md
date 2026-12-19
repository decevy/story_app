# Backend conventions

Conventions for the .NET code under `src/`. Tests have their own in `tests/AGENTS.md`.

## Structure

- **Layers per module:** Domain (plain C#, references nothing but Vogen) ← Application ← Infrastructure; Api uses Application. Api never references Infrastructure: only hosts reference both.
- **Other modules see only the public projects.** `PublicApi` holds interfaces and DTOs for synchronous questions and references nothing; `IntegrationEvents` holds event records and references `Common.Application`. The module's Application project implements its PublicApi and publishes its IntegrationEvents.
- **Contracts have their own types.** PublicApi and IntegrationEvents never expose a domain type, not even an enum: they declare their own. The Application project maps between the two in one Mapperly mapper, `ContractMapper.cs`, with enums by name, so a member one side lacks fails the build. Logic beyond a one-to-one copy (flattening, choosing what to show) stays hand-written. The HTTP API is the module's own and may use its domain types; its contract is the JSON.
- **`StoryApp.Common.<Layer>`** holds technical building blocks for several modules: no domain concepts, no module references, the same layer rule (a Domain project references at most Vogen and `Common.Domain`). Code one module uses stays in that module; implementations with heavy dependencies (a broker client) stay out of Common.
- **Registration:** each layer project with services has a static `DependencyInjection` class with `Add<Module><Layer>()` on `IServiceCollection` (taking `IConfiguration` only when it reads configuration); an Api project maps its endpoints with `Map<Module>Endpoints()`. The host calls them in `Program.cs`. A layer references another layer only for its own code, never just to register it.

## Ids

Each concept has its own id: a `readonly partial struct` with Vogen's `[ValueObject<Guid>]`, in the module's lowest layer, next to the subject it identifies (`Sessions/SessionId.cs`). `Validate` rejects `Guid.Empty`. Ids the module creates get a static `New()` calling `Guid.CreateVersion7()` (Vogen's own factory makes version 4); where a framework dictates a plain `Guid` key, the entity sets a version 7 `Guid` itself and the id has no `New()` (ASP.NET Core Identity's `User`, from whose `Id` Identity's `UserId` is made).

## Application services

- Use cases are `<Verb>Async` methods on concrete `<Subject>Service` classes, one per responsibility, registered without an interface. Split a service that keeps growing or holds unrelated use cases.
- Input is plain parameters with the `CancellationToken` last. Bundle values into a named type only when they mean one thing together and recur (`Credentials`).
- Endpoints call services directly: no mediator, no command or handler types.

## Data

- **Writes** go through a repository per aggregate, **reads** through a query interface per module returning DTOs shaped for one use. Both are defined in Application and implemented in Infrastructure, so Application has no EF Core.
- **Saving:** a use case changes one aggregate, and its repository saves it (calls `SaveChangesAsync` itself); there is no separate unit of work. An aggregate holds only what its rules need: what screens show is read through the query interface, not by loading it into the aggregate.
- **DbContext setup** goes through the helper in `Common.Infrastructure`, which sets up Npgsql, `UseSnakeCaseNamingConvention()` and the migration history in `<schema>.__ef_migrations_history`.
- **Mapping** uses the Fluent API in Infrastructure (`OnModelCreating` or configuration classes), with no mapping attributes. Names a framework sets itself (ASP.NET Core Identity's tables) are renamed in the mapping to match the snake_case convention.
- **Ids** are converted by one generic `GuidIdConverter<TId>` in Infrastructure, registered per id in `ConfigureConventions` (`Properties<StoryId>().HaveConversion<GuidIdConverter<StoryId>>()`), the same way as enums. It works through Vogen's `IVogen<TSelf, TPrimitive>` interface, which the ids' project turns on with `[assembly: VogenDefaults(staticAbstractsGeneration: ...)]`, so Domain needs no EF Core. They are stored as `uuid`.
- **Enums** are stored as snake_case text, not numbers, in columns and in JSON alike. Their numeric values don't matter; their names are stored, so never rename a value.
- **Relationships:** a part carries its owner's id (`Writer.StoryId`, `Passage.StoryId`), so the domain reads what belongs to what and every foreign key is a real property. The owner also holds a collection of its parts when its rules need them and they are few (`Story.Writers`); parts that are stored and read on their own or grow without bound are not in a collection (a story's passages). No shadow properties.
- **Value objects without identity** that are always read and written with their owner (a passage's segments) are a complex collection stored as `jsonb`, not a table of their own.
- **Migrations** are created with `dotnet ef` (commands in the README). In Development the host applies every module's migrations at startup; outside Development it never migrates.

## Errors

| Kind | Raised as | Answer |
|---|---|---|
| Malformed request | the API's validation | **400** before any service runs |
| Expected outcome (email in use, not found, not allowed) | `ErrorOr<T>` with an `Error` from Application or Infrastructure | by `ErrorType`: Validation 400, NotFound 404, Conflict 409, Forbidden 403 |
| Broken domain rule | `DomainException.ThrowIf(condition, code, message)` in the domain (`Common.Domain`) | **422** |
| Anything else, including `ArgumentException` from below the API | whatever is thrown | **500**, with only a trace id |

- In a domain method, check the shape of the input (`ArgumentException`) before any domain rule, so the same bad input always gets the same answer.
- A library exception that stands for an expected outcome (a unique violation when two registrations race) is caught in Infrastructure and returned as an `Error`.
- Each module defines its errors in one place, with a stable code `<module>.<snake_case>` (`identity.email_in_use`) and an English description. A module with a domain keeps all its codes as constants in one `<Module>Codes` class in its Domain, each named after its code (`StoriesCodes.NotYourTurn`), so domain rules and Application errors share them. Codes are a contract with the frontend: never rename them; tests assert them as literal strings, so a rename fails a test.

## Endpoints

- Endpoints of one subject share a static class (`IdentityEndpoints`) with a `private static` handler per endpoint, under a `MapGroup` per route prefix.
- A handler calls one service method and returns typed results listing its answers (`Results<Created<RegisterResponse>, ProblemHttpResult>`): an `Error` through `ToProblem()` from `Common.Api`, a value through `TypedResults`.
- Request and response types are records named after the endpoint (`RegisterRequest`), validated with attributes. `AddValidation()` goes in the module's `Add<Module>Api()`, because its source generator only sees that project.
- Declare error statuses as metadata (`ProducesValidationProblem()`, `ProducesProblem(409)`) so OpenAPI knows them.

## Logging

- Log what the framework doesn't: background work and decisions to skip work, at Information; caught-and-handled
  failures at Error. Don't log and rethrow.
- Keep it light: preferably one log call in the code as it is. Reshape code or build the message with logic only when
  the log really needs it.
- Structured templates (`{StoryId}`), ids and numbers only: never secrets or story text.
