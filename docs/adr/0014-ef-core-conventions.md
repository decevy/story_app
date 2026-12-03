# 0014. EF Core conventions

- **Status:** Accepted
- **Date:** 2026-11-30

> **Summary.** In the context of a `DbContext` per module on PostgreSQL, facing mapping, naming and migration habits that would otherwise differ per module, we decided for mapping with the Fluent API in Infrastructure, snake_case names, migration history in the module's own schema and migrations applied by hand with the host as startup project, and against mapping attributes, EF Core's default PascalCase names, one shared history table or migrating at startup, to keep classes free of EF Core, make the database pleasant to query and let a module's schema move as one piece, accepting an extra package and a manual step after pulling a migration.

## Context

[ADR-0002](0002-data-ownership.md) gives every module its own PostgreSQL schema and its own `DbContext` with its own migrations. The Identity module is the first to have one; Stories, AiWriter and Lore follow. Without shared habits, each module would map its classes, name its tables and run its migrations in its own way.

PostgreSQL folds names without quotes to lower case. EF Core quotes every name and keeps its PascalCase, so a table `AspNetUsers` can only be queried as `"AspNetUsers"`.

## Considered options

1. **Mapping:** EF Core's conventions only; attributes on the classes (`[Table]`, `[Key]`); the Fluent API in Infrastructure, with conventions for the rest.
2. **Names:** EF Core's defaults (PascalCase, quoted); snake_case by hand per table; snake_case for all tables, columns, keys and indexes through the `EFCore.NamingConventions` package.
3. **Migration history:** one `__EFMigrationsHistory` table in `public`, shared by all modules; a history table in each module's schema.
4. **Applying migrations:** by the host at startup; by hand with `dotnet ef database update`.

## Decision

- **Classes are mapped with the Fluent API in the module's Infrastructure project.** Conventions cover what they get right; the `DbContext` (`OnModelCreating`) or a configuration class covers the rest. No mapping attributes, also not on classes in Infrastructure, so all mapping is in one place. Domain stays free of EF Core ([ADR-0001](0001-solution-structure.md)).
- **All names are snake_case,** through `UseSnakeCaseNamingConvention()` on every `DbContext`: tables, columns, keys and indexes (`identity.users`, `password_hash`, `ix_users_normalized_email`). Names that a framework sets explicitly, such as the tables and indexes of ASP.NET Core Identity, are renamed in the mapping to follow the same pattern.
- **Each module keeps its migration history in its own schema,** as `<schema>.__ef_migrations_history`, so the history moves with the module.
- **Migrations are created and applied by hand,** with `dotnet ef` from the repository's tool manifest and the host as startup project, because it holds the real configuration. Hosts never migrate at startup. The commands are in the README.
- Generated migration code is marked as generated in `.editorconfig`, so analyzers skip it.

## Consequences

**Positive**
- Domain classes and Infrastructure classes carry no database details.
- Tables and columns can be queried in `psql` without quotes.
- A module's tables and its migration history move together when the module gets its own database.
- Starting the host or its tests never changes the database.

**Negative**
- One more package on every module's Infrastructure (`EFCore.NamingConventions`).
- After pulling a new migration, every developer runs `dotnet ef database update` once per module that changed.
- The `dotnet ef` commands are long, because they name both the module and the host.

**Follow-up**
- How migrations are applied in production, with the Kubernetes work.
- A helper in `StoryApp.Common.Infrastructure` that sets up a module's `DbContext` with these conventions, once a second module needs it.
