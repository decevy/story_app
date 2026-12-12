---
status: proposed
---

# Expected outcomes are results, broken domain rules are exceptions

Application and Infrastructure return expected outcomes (email in use, not found, not allowed) as `ErrorOr` results, so an endpoint's signature shows what it can answer, while the domain throws `DomainException` for broken rules, answered as 422, so it stays free of dependencies. A malformed request is rejected by the API's validation with a 400 before any service runs, which makes an `ArgumentException` from deeper down a bug and a 500, not a 400.

An outcome a correct client can run into (writing when it is not your turn, after a lost answer or from a second device) is an expected outcome, even when the domain guards the same rule: the service checks it first and returns a 409, and the domain's check stays as a safety net. Each `DomainException` carries a stable code (`stories.<snake_case>`) next to its message, sent as the extension `code` like an `Error`'s, so the frontend can tell rules apart; `DomainException` lives in `Common.Domain` and one handler in `Common.Api` answers it. A user asking for a story they don't write in gets the same 404 as for a story that doesn't exist, so the API never tells whether a story exists.

## Considered Options

- **Exceptions for expected outcomes too**: normal program flow through exceptions, and an endpoint's answers hidden in the layers below.
- **Results all the way into the domain**: every invariant unpacked by every caller, and a dependency in Domain.
- **"Not your turn" as a broken domain rule (422)**: a client that did nothing wrong would get the answer meant for a bug in its own logic.
- **403 for a story you don't write in**: a more precise answer, but it confirms the story exists.
