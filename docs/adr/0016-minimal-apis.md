# 0016. Minimal APIs

- **Status:** Proposed
- **Date:** 2026-12-03

> **Summary.** In the context of an Api layer per module that answers HTTP requests, facing the question of how endpoints are written so every module looks the same, we decided for minimal APIs with typed results, one class per subject, and against MVC controllers and a file per endpoint, to show each endpoint's answers in its signature and keep the code between a request and the service short, accepting OpenAPI metadata that has to be kept in step with the code by hand.

## Context

[ADR-0001](0001-solution-structure.md) gives each module an Api layer with its endpoints, and [ADR-0013](0013-module-registration.md) has each Api project map them with `Map<Module>Endpoints()`. Neither says how an endpoint is written. The Identity module has the first one (registering); logging in, refreshing and logging out follow, and Stories will have many more. [ADR-0011](0011-error-handling.md) asks that an endpoint's return type lists its answers, and that the request shape is validated before a service is called.

## Considered options

1. **MVC controllers,** a class per resource with action methods and attributes. Familiar, but it brings the MVC pipeline, filters and model binding for what is a thin layer, and an action's answers are not visible in its return type (`IActionResult`).
2. **Minimal APIs, one class per subject,** such as `IdentityEndpoints` with a `private static` method per endpoint. The current ASP.NET Core default, with typed results and the built-in validation; no extra mechanism.
3. **Minimal APIs, one file per endpoint** (request, response and handler together, the REPR pattern), found through an `IEndpoint` interface. Small files that keep together what belongs together, but it needs an interface of its own and registration through reflection or a source generator.

## Decision

We take option 2.

- **Each Api project maps its endpoints in `Map<Module>Endpoints()`,** with a `MapGroup` per route prefix (`/api/auth`).
- **Endpoints of one subject share a static class,** such as `IdentityEndpoints`, with a `private static` handler method per endpoint. A class that grows too large is split by subject (`StoryEndpoints`, `PassageEndpoints`), not by endpoint.
- **A handler asks for its service and returns a typed result.** The return type lists the answers: `Results<Created<RegisterResponse>, ProblemHttpResult>`. A handler calls one service method and turns its `ErrorOr` result into an answer: an error through `ToProblem()` from `StoryApp.Common.Api`, a value through `TypedResults`. It holds no logic of its own.
- **Request shapes are validated by the built-in minimal-API validation:** `AddValidation()` in the module's `Add<Module>Api()`, with attributes on the request types. `AddValidation()` must be called in the project that holds the endpoints and request types, because its source generator only sees that project. An invalid request gets a 400 before the handler runs.
- **Request and response types are records** in the Api project, named after the endpoint: `RegisterRequest`, `RegisterResponse`.
- **Error answers are also declared as metadata** (`ProducesValidationProblem()`, `ProducesProblem(409)`), because `ProblemHttpResult` does not say which statuses it can carry and OpenAPI would not know them otherwise.

## Consequences

**Positive**
- An endpoint's signature shows its answers, and the compiler checks that the handler returns only those.
- Every module's endpoints have the same shape, and the code from request to service is a few lines.
- No MVC pipeline and no extra mechanism to find endpoints.

**Negative**
- The `Produces…` metadata can drift from what a handler really returns; tests check the behaviour, not the metadata.
- A class per subject grows with every endpoint and will need splitting at some point.

**Follow-up**
- With OpenAPI: consider a snapshot test of the OpenAPI document, so drifting metadata shows up.
- Authorization on groups and endpoints (`RequireAuthorization`), with the bearer validation of [ADR-0012](0012-authentication.md).
