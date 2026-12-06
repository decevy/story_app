# Agent instructions — StoryApp

This repository is being **rebuilt from scratch**. Read `README.md` for the product idea, the target architecture and the roadmap.

## `legacy/` is reference only

- `legacy/` holds the previous version (also tagged `v0-legacy`). **Do not change, build or extend it.**
- You may read it to see how something worked before. When you port an idea, rewrite it in the new structure. Don't copy whole files.
- Parts of the legacy code come from the chat-app era (typing indicators, user search, system passages, writer management, Redis without a function). Don't treat them as requirements. Every feature is reassessed before it comes back.
- The old docs (`legacy/AGENTS.md`, `legacy/storyapp-ng/SPEC.md`, the `roadmap` skill under `legacy/.claude/`) describe the old code, not the new one.
- `legacy/` is removed once the new version has taken over everything worth keeping.

## How we work

- **The owner decides the design and reviews every ticket.** Design is settled before building (`/grill-with-docs`, `/to-spec`, `/to-tickets`). Leave `TODO`s for the owner only when the owner asks for them, each with a short hint.
- **Commit per ticket; push only after review.** Commit your work on the current branch when a ticket is built; the owner reviews those commits before anything is pushed or a PR is opened.
- **Branches** are named `<type>/<slug>` (`feature/health-endpoint`, `bug/token-refresh`).
- **ADRs** follow the domain-modeling skill's format and bar. Every ADR carries `status` frontmatter (`proposed`, `accepted`, `deprecated` or `superseded by ADR-NNNN`); a superseded ADR stays, pointing at its successor.
- **Create folders, projects, base classes and abstractions when real code first needs them.**

## Backend conventions

### Structure

- **Layers per module:** Domain (plain C#, references nothing) ← Application ← Infrastructure; Api uses Application. Api never references Infrastructure: only hosts reference both.
- **Other modules see only the public projects.** `PublicApi` holds interfaces and DTOs for synchronous questions and references nothing; `IntegrationEvents` holds event records and references `Common.Application`. The module's Application project implements its PublicApi and publishes its IntegrationEvents.
- **`StoryApp.Common.<Layer>`** holds technical building blocks for several modules: no domain concepts, no module references, the same layer rule (a Domain project references at most `Common.Domain`). Code one module uses stays in that module; implementations with heavy dependencies (a broker client) stay out of Common.
- **Registration:** each layer project with services has a static `DependencyInjection` class with `Add<Module><Layer>()` on `IServiceCollection` (taking `IConfiguration` only when it reads configuration); an Api project maps its endpoints with `Map<Module>Endpoints()`. The host calls them in `Program.cs`. A layer references another layer only for its own code, never just to register it.

### Ids

Each concept has its own id: a `readonly partial struct` with Vogen's `[ValueObject<Guid>]`, in the module's lowest layer, next to the subject it identifies (`Sessions/SessionId.cs`). `Validate` rejects `Guid.Empty`. Ids the module creates get a static `New()` calling `Guid.CreateVersion7()` (Vogen's own factory makes version 4); where a framework dictates a plain `Guid` key, the entity sets a version 7 `Guid` itself and the id has no `New()` (ASP.NET Core Identity's `User`, from whose `Id` Identity's `UserId` is made).

### Application services

- Use cases are `<Verb>Async` methods on concrete `<Subject>Service` classes, one per responsibility, registered without an interface. Split a service that keeps growing or holds unrelated use cases.
- Input is plain parameters with the `CancellationToken` last. Bundle values into a named type only when they mean one thing together and recur (`Credentials`).
- Endpoints call services directly: no mediator, no command or handler types.

### Data

- **Writes** go through a repository per aggregate, **reads** through a query interface per module returning DTOs shaped for one use. Both are defined in Application and implemented in Infrastructure, so Application has no EF Core.
- **Mapping** uses the Fluent API in Infrastructure (`OnModelCreating` or configuration classes), with no mapping attributes. Every `DbContext` calls `UseSnakeCaseNamingConvention()`; names a framework sets itself (ASP.NET Core Identity's tables) are renamed in the mapping to match. Migration history lives in `<schema>.__ef_migrations_history`.
- **Migrations** are created with `dotnet ef` (commands in the README). In Development the host applies every module's migrations at startup; outside Development it never migrates.

### Errors

| Kind | Raised as | Answer |
|---|---|---|
| Malformed request | the API's validation | **400** before any service runs |
| Expected outcome (email in use, not found, not allowed) | `ErrorOr<T>` with an `Error` from Application or Infrastructure | by `ErrorType`: Validation 400, NotFound 404, Conflict 409, Forbidden 403 |
| Broken domain rule | `DomainException.ThrowIf(...)` in the domain | **422** |
| Anything else, including `ArgumentException` from below the API | whatever is thrown | **500**, with only a trace id |

- A library exception that stands for an expected outcome (a unique violation when two registrations race) is caught in Infrastructure and returned as an `Error`.
- Each module defines its errors in one place, with a stable code `<module>.<snake_case>` (`identity.email_in_use`) and an English description. Codes are a contract with the frontend: never rename them.

### Endpoints

- Endpoints of one subject share a static class (`IdentityEndpoints`) with a `private static` handler per endpoint, under a `MapGroup` per route prefix.
- A handler calls one service method and returns typed results listing its answers (`Results<Created<RegisterResponse>, ProblemHttpResult>`): an `Error` through `ToProblem()` from `Common.Api`, a value through `TypedResults`.
- Request and response types are records named after the endpoint (`RegisterRequest`), validated with attributes. `AddValidation()` goes in the module's `Add<Module>Api()`, because its source generator only sees that project.
- Declare error statuses as metadata (`ProducesValidationProblem()`, `ProducesProblem(409)`) so OpenAPI knows them.

### Tests and build

- Per module: `UnitTests` (domain rules and use cases, with fakes for what services need from outside) and `IntegrationTests` (Infrastructure and Api against real PostgreSQL in Testcontainers). `StoryApp.Host.Tests` tests the whole host through `WebApplicationFactory`.
- xUnit v3 with AwesomeAssertions; test names follow `Method_Scenario_Expected`.
- The build treats warnings as errors. A rule that doesn't fit a part of the code is switched off for that part in `.editorconfig`, with a comment saying why.

## Frontend conventions

- Specs use Testing Library and assert what the user sees.
- A lint rule that doesn't fit is switched off in `eslint.config.js`, with a comment saying why.
- Per-environment settings go in `AppConfig` (`src/app/core/config/`), read from `config.json` at startup.

## Agent skills

### Issue tracker

Issues live in Linear (team Decevy, project Story App), through the Linear MCP tools. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`), in Linear's `triage` label group. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
