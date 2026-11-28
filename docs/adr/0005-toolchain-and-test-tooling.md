# 0005. Toolchain and test tooling

- **Status:** Proposed
- **Date:** 2026-11-28

> **Summary.** In the context of setting up the solution from [ADR-0001](0001-solution-structure.md) and the test projects from [ADR-0004](0004-test-strategy.md), facing tooling choices that every project inherits, we decided for .NET 11 with a pinned SDK, the `.slnx` solution format, a strict build, and xUnit v3 on Microsoft Testing Platform with AwesomeAssertions, and against an LTS release, the classic `.sln` and the VSTest runner, to start on current tooling and catch problems at build time, accepting a major upgrade within a year and a build that fails on every warning.

## Context

ADR-0001 and ADR-0004 describe which projects exist, not which tools build and test them. ADR-0004 leaves the test framework as a follow-up. These choices are made once, apply to every project that comes later, and are expensive to change when there are many projects. They are therefore recorded together here.

## Considered options

1. **Runtime: .NET 10 (LTS) or .NET 11 (STS).** LTS is supported for three years; STS for two, with the next major release a year away. The project is young and not yet in production, so the shorter support window costs little.
2. **Solution format: `.sln` or `.slnx`.** `.sln` works everywhere but is hard to read and merge. `.slnx` is plain XML and supported by the .NET SDK, Visual Studio and Rider.
3. **Test runner: VSTest or Microsoft Testing Platform.** VSTest is the classic runner. Microsoft Testing Platform is the default for `dotnet test` since .NET 10; xUnit v3 is built for it and test projects become executables.
4. **Assertions: xUnit's `Assert`, Shouldly or AwesomeAssertions.** `Assert` needs no package but gives terse failure messages. Shouldly and AwesomeAssertions (the open-source fork of FluentAssertions) give readable messages; AwesomeAssertions covers more cases, such as object graphs and collections.

## Decision

**Toolchain**
- Target **.NET 11** (`net11.0`), set once in `Directory.Build.props`.
- Pin the SDK in `global.json` to `11.0.100` with `rollForward: latestFeature`: newer 11.x SDKs are used, a 12.x SDK is not picked up by accident.
- The solution is **`StoryApp.slnx`**.
- Package versions are managed centrally in `Directory.Packages.props`.

**A strict build**
- Every project builds with **warnings as errors**, analyzers at `latest-recommended`, nullable reference types, and code style enforced in the build (`EnforceCodeStyleInBuild`).
- The code style lives in `.editorconfig`. Rules set to `warning` there break the build, including unused usings (which requires `GenerateDocumentationFile`; missing XML docs, CS1591, are not required).
- A rule that does not fit a part of the code is switched off for that part in `.editorconfig`, with a comment saying why, not with `#pragma` in the code.

**Tests**
- **xUnit v3** on **Microsoft Testing Platform** (`xunit.v3.mtp-v2`, `test.runner` in `global.json`).
- **AwesomeAssertions** for assertions in every test project.
- Test names follow `Method_Scenario_Expected` (for example `HealthEndpoint_WhenHostIsUp_Returns200`). CA1707 (no underscores in member names) is therefore off under `tests/`.

This settles the follow-up "choose the test framework" from ADR-0004. The architecture test library is still chosen when the architecture tests are written.

## Consequences

**Positive**
- Every project gets the same settings without repeating them.
- Mistakes that analyzers can see fail the build locally, not later in review.
- The solution file is readable and merges cleanly.

**Negative**
- .NET 11 support ends earlier than .NET 10's; an upgrade to .NET 12 is needed within about a year.
- A strict build sometimes fails on a rule that does not fit; switching it off is a deliberate change in `.editorconfig`.
- AwesomeAssertions is a dependency of every test project.

**Follow-up**
- Upgrade to .NET 12 when it is released.
