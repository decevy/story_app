# Test conventions

- Per module: `UnitTests` (domain rules and use cases, with fakes for what services need from outside) and `IntegrationTests` (Infrastructure and Api against real PostgreSQL in Testcontainers). `StoryApp.Common.UnitTests` covers the `StoryApp.Common.*` building blocks. `StoryApp.Host.Tests` tests the whole host through `WebApplicationFactory`.
- Tests that need the host or a database use `HostFactory` from `StoryApp.Testing`: the host in Development against a throwaway PostgreSQL, which the host migrates itself. A module's `IntegrationTests` share one per project as an `AssemblyFixture`. The PostgreSQL version for tests is set there and nowhere else.
- xUnit v3 with AwesomeAssertions; test names follow `Method_Scenario_Expected`.
