# Test conventions

- Per module: `UnitTests` (domain rules and use cases, with fakes for what services need from outside) and `IntegrationTests` (Infrastructure and Api against real PostgreSQL in Testcontainers). `StoryApp.Host.Tests` tests the whole host through `WebApplicationFactory`.
- xUnit v3 with AwesomeAssertions; test names follow `Method_Scenario_Expected`.
