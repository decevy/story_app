# 0010. Identifiers

- **Status:** Accepted
- **Date:** 2026-11-29

> **Summary.** In the context of modules that refer to each other's data by ID and may later become services, facing ids that are mixed up, guessable or only known after saving, we decided for a strongly-typed id per concept, wrapping a UUID version 7 that the domain creates, generated with Vogen, with each module defining its own type for another module's id, and against database integers, plain `Guid`s or a shared id library, to let the compiler catch mixed-up ids and keep ids unique across modules, accepting a source-generator dependency in the domain and wider keys than integers.

## Context

[ADR-0002](0002-data-ownership.md) lets modules refer to each other's data by ID only, and a module may later move to its own database. The Stories domain is the first to need ids: a story, its writers and passages, and the Identity user behind a human writer. Several of them are passed side by side (`AddPassage(writerId, …)` next to a story id and a user id), so a mix-up should not compile. The domain also needs the id of a new passage before anything is saved, to return it and to put it in events.

## Considered options

1. **Value:** database-generated integers; random UUIDs (version 4); time-ordered UUIDs (version 7).
2. **Type:** plain `Guid` everywhere; a hand-written `readonly record struct` per id; a generated struct per id (Vogen, StronglyTypedId).
3. **Another module's id** (a writer's `UserId`): a shared type in `StoryApp.Common`; a type in the owning module's PublicApi; an own type in each module that uses it.

Integers are short and readable, but only exist after saving, collide once data from two databases meets, and can be guessed in a URL. Version 4 UUIDs avoid that but are random, so new rows land all over a B-tree index. A hand-written record struct still allows `default` and `new()`, which give an empty id without any check, and needs its own EF Core and JSON converters.

## Decision

- **Every concept gets its own id type** (`StoryId`, `WriterId`, `PassageId`, `UserId`), a `readonly partial struct` with Vogen's `[ValueObject<Guid>]` in the module's `Domain/Ids/` folder.
- **The domain creates ids** with a static `New()` that calls `Guid.CreateVersion7()`. Vogen's own factory for Guids uses version 4, so we don't use it. An id that the module never creates (such as `UserId`) has no `New()`.
- **`Guid.Empty` is invalid.** Each id validates it in `Validate`, so a missing id fails where it arises. Vogen reports `default` and `new()` of an id as compile errors (VOG009, VOG010).
- **Another module's id is an own type in the module that uses it.** Stories defines `UserId` itself; only the `Guid` crosses the module boundary (from the access token or an integration event). Common holds no domain concepts and Domain does not reference it ([ADR-0001](0001-solution-structure.md)). If two modules ever need to agree on such a type in code, it goes in the owning module's PublicApi.
- **Default Vogen conversions** (`TypeConverter` and System.Text.Json), both from the BCL. Ids appear in JSON as a plain UUID string.

## Consequences

**Positive**
- Passing a `WriterId` where a `UserId` is expected does not compile.
- Ids are known before saving and unique across modules and databases, so a module can move to its own database without renumbering.
- Version 7 ids sort by creation time, so inserts stay at the end of the index.
- Ids in URLs cannot be guessed by counting.

**Negative**
- The Domain projects reference Vogen: a source generator plus a small runtime assembly (`Vogen.SharedTypes`).
- A UUID is 16 bytes instead of 4 or 8, and harder to read in logs than a number.
- The same Identity user has a separate `UserId` type in every module that stores it.

**Follow-up**
- EF Core value converters for the ids, and `uuid` columns in PostgreSQL, with the first Infrastructure project.
- Identity's user key must be a `Guid` for `UserId` to fit; settled with the Identity work.
