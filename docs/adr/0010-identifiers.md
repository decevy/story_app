---
status: proposed
---

# Strongly-typed UUIDv7 ids, one type per module

Every concept gets its own id type, a Vogen struct wrapping a UUID version 7 that the domain creates itself, so mixed-up ids don't compile, ids exist before saving, and they stay unique when a module moves to its own database. A module that stores another module's id (Stories' `UserId`) defines its own type for it, so only the `Guid` crosses the boundary and Domain keeps referencing nothing but Vogen.

## Considered Options

- **Database integers**: only known after saving, collide across databases and can be guessed in a URL.
- **Plain `Guid`s or hand-written record structs**: no protection against mix-ups, or `default` and `new()` giving an empty id unchecked.
- **A shared `UserId` in Common**: would put a domain concept in Common and make Domain depend on it.
