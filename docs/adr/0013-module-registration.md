# 0013. Module registration

- **Status:** Proposed
- **Date:** 2026-11-30

> **Summary.** In the context of modules split into layer projects and composed by one or more hosts, facing the need to register each module's services and endpoints without bending the layer rules, we decided that each layer project registers only its own services and the host calls them, and against registering a module from its Api or Infrastructure project or from an extra composition project per module, to keep composition in the host and the layer references as ADR-0001 defines them, accepting two or three lines per module in each host.

## Context

[ADR-0001](0001-solution-structure.md) splits every module into layer projects and lets the compiler guard which layer may use which: Api and Infrastructure both use Application, but not each other. A host has to register the services of every module it runs (use cases, the `DbContext`, stores) and map its endpoints. The Identity module is the first to need this.

There will be more than one host. `StoryApp.Host` runs all modules now and stays as the Story API after a split; every service that is split off, such as the AiWorker, gets a host of its own. Not every module has every layer: AiWriter has no Api, Realtime has no Application.

Registration needs to know the classes it registers. The `DbContext` lives in Infrastructure, so only Infrastructure, or something that references it, can register it.

## Considered options

1. **One registration method per module in Api,** with Api referencing Infrastructure for it. One line per module in the host, but Api gains a reference the layer rules forbid, only to serve the host, and a module without Api needs another place.
2. **Infrastructure registers itself; Api registers Application and itself.** The references stay as they are, but Api does Application's work, and a module without Api needs another place.
3. **Infrastructure registers Application and itself; Api only maps endpoints.** One registration line per module and no new references, but the database layer takes on registering the use cases.
4. **Each layer registers only itself; the host calls each of them.** No layer works for another, and the same rule holds for every module, whatever layers it has. The host has two or three lines per module.
5. **An extra composition project per module** that references all its layers. Tidy for the host, but an extra, nearly empty project per module.

## Decision

We take option 4. **Composition belongs to the host; each layer only registers what it contains.**

- **A layer project with services to register** has one static class `DependencyInjection` with one extension method on `IServiceCollection`, named `Add<Module><Layer>`, for example `AddIdentityApplication()` and `AddIdentityInfrastructure(IConfiguration)`. It takes `IConfiguration` only when it reads configuration, and returns the `IServiceCollection`.
- **An Api project maps its endpoints** with `Map<Module>Endpoints()` on `IEndpointRouteBuilder`. If it ever has services of its own to register, it gets an `Add<Module>Api()` like any other layer.
- **A layer with nothing to register has no method.** It is not created ahead of time.
- **The host references the layer projects of the modules it runs** and calls their methods in `Program.cs`. When that list grows too long, the host may group a module's calls in a file of its own, such as `Modules/Identity.cs`; that is still host code.
- No layer references another layer only to register it.

## Consequences

**Positive**
- The layer references stay exactly as ADR-0001 defines them.
- One rule for every module, also for modules without Api or Application.
- A split-off service's host composes its module the same way.

**Negative**
- Each host lists two or three calls per module and has to know which layers a module has.
- A forgotten call shows up at startup or on the first request that needs the service, not at compile time. In Development, ASP.NET Core validates registrations when the host is built, and host tests run in Development.

**Follow-up**
- An architecture test that a module's Api never references its Infrastructure and that only hosts reference both, with the architecture test project of [ADR-0004](0004-test-strategy.md).
