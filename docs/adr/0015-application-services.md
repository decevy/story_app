# 0015. Application services

- **Status:** Accepted
- **Date:** 2026-12-02

> **Summary.** In the context of an Application layer per module that holds the use cases, facing the question of how to shape them so every module looks the same, we decided for concrete services per responsibility with plain parameters, and against one service per module, a class per use case and a mediator, to keep a familiar shape in which each service holds what belongs together, accepting that someone has to decide which service a new use case belongs to.

## Context

[ADR-0001](0001-solution-structure.md) gives each module an Application layer for its use cases, with interfaces for what they need from the outside. It does not say how those use cases are shaped. The Identity module is the first to have one (registering), and logging in, refreshing and logging out follow. Stories, AiWriter and Lore will have many more use cases, so the shape chosen now becomes the pattern for every module.

## Considered options

1. **One service per module,** such as an `AuthService` with every Identity use case. Familiar, but it grows with every use case, and each method gets every dependency: registering would need sessions and tokens it never uses.
2. **A service per responsibility,** such as `AccountService` for the account and `SessionService` for logging in, refreshing and logging out. Familiar, and each service holds use cases that share their logic and dependencies. A new use case needs a decision about where it belongs.
3. **A class per use case,** such as `RegisterUser` with a single `HandleAsync`. Each class is small and asks only for what it needs, but there are many classes, and logic shared between them needs a home of its own anyway.
4. **Commands and handlers through a mediator** (for example MediatR). Like option 3, with a command object per use case and a call through `mediator.Send`. Adds a dependency and a step between the caller and the code that runs.

## Decision

- **Use cases are methods on services, one service per responsibility.** A service holds use cases that belong together: they work on the same thing and share logic or dependencies. A service that keeps growing, or holds use cases with nothing in common, is split.
- **Services are concrete classes, registered in the DI container without an interface.** Endpoints ask for the service itself. Tests replace what the service needs from the outside (the interfaces from [ADR-0001](0001-solution-structure.md)), not the service.
- **No mediator,** and no command or handler types.
- **Names:** `<Subject>Service`, with methods named `<Verb>Async`: `AccountService.RegisterAsync`, `SessionService.LogInAsync`.
- **Input as plain parameters,** with the `CancellationToken` last. There is no request type per method and no rule such as "a record from N parameters on". Values are bundled only when they mean one thing together and come back together in several places; they then get a type with a name of its own, such as `Credentials`, not `LogInRequest`. A long parameter list is a signal to look for such a type or to split the method.

## Consequences

**Positive**
- Every module's Application layer has the same, familiar shape.
- A service asks only for what its own use cases need.
- Calls read directly, from the endpoint to the code that runs.

**Negative**
- Each new use case needs a decision about which service it belongs to, and a service may need splitting later.
- Without a mediator, behaviour shared by all use cases (logging, transactions) is not added in one place.

**Follow-up**
- `SessionService` in the Identity module, with logging in.
- The services of Stories, with its first use cases.
