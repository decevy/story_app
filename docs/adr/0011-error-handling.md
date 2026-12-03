# 0011. Error handling

- **Status:** Proposed
- **Date:** 2026-12-03

> **Summary.** In the context of modules whose code fails either because a request is malformed, because a user runs into an expected outcome, because a rule of the domain is broken, or because of a bug, we decided for four kinds of error (malformed input checked by the API, expected outcomes returned as `ErrorOr` results from Application and Infrastructure, domain rules thrown as `DomainException`, everything else a bug), answered as ProblemDetails with 400, a status per error type, 422 and 500, and against exceptions for every failure or results all the way into the domain, to show in each endpoint's signature what can go wrong, avoid exceptions for normal program flow and keep the domain free of dependencies, accepting a library in Application and Infrastructure and two mechanisms side by side.

## Context

The modules reject requests for four different reasons:

- **The request is malformed,** wrong in any app: a missing field, an invalid email address, an unknown enum value such as `(Seam)99`.
- **The request is well-formed, but a user runs into an expected outcome:** the email address is already in use, the story does not exist, the user may not do this. A correct client meets these in normal use.
- **The request would break a rule of the domain:** a second AI writer, no human writer, a writer who is not a member. A correct client never offers these, so reaching one means the client is wrong; the domain guards them so it never ends up in an invalid state.
- **Something unexpected happens:** a null reference, a failing database.

The API needs to tell these apart. An earlier version of this ADR threw an exception for the second kind too (`ConflictException`, mapped by the host). That uses exceptions for normal program flow, and an endpoint's signature did not show which errors it can answer.

## Considered options

1. **One exception for every error,** mapped to 400. Simple, but a bug in our own code then looks like a user error and never shows up as a 500.
2. **Exceptions for expected outcomes and domain rules,** each type mapped to a status by one handler in the host. Endpoints stay short, but the possible answers are hidden in the layers below, and exceptions carry normal program flow.
3. **Results everywhere, the domain included** (`Result<Passage>` from `story.AddPassage`). Every failure is visible in a signature, but the domain needs a result type and therefore a dependency, and every invariant has to be unpacked by every caller.
4. **Results for expected outcomes in Application and Infrastructure; exceptions for domain rules and bugs.** Endpoints show their answers, the domain stays free of dependencies and keeps guarding its invariants with exceptions.

For the result type: a small type of our own, or the **ErrorOr** library.

## Decision

We take option 4, with ErrorOr. The question for each check is: *is it wrong in any app, can a correct client run into it, or does it break a rule only a wrong client reaches?*

| Kind | Example | Thrown or returned | API answer |
|---|---|---|---|
| Malformed input | missing field, invalid email, unknown enum value | the API's validation; deeper down a standard exception (`ArgumentException`) | **400**, from the API's validation, before any service is called |
| Expected outcome | email in use, not found, not allowed | `ErrorOr<T>` with an `Error` from Application or Infrastructure | per `ErrorType`: Validation **400**, NotFound **404**, Conflict **409**, Forbidden **403** |
| Domain rule | second AI writer, no human writer, not a member | `DomainException` from the domain | **422**, from one handler in the host |
| Anything else | a null reference, a failing database | whatever is thrown | **500** |

- **The API validates the shape of every request** and answers 400 before a service is called. Reaching a shape guard deeper down means the API missed a check, so `ArgumentException` is a bug and maps to **500, not 400**.
- **Application and Infrastructure return expected outcomes as `ErrorOr<T>`.** They do not throw for them. An exception from a library that stands for an expected outcome (such as a unique violation when two registrations race) is caught where it arises, in Infrastructure, and returned as an `Error`.
- **Each module defines its errors in one place,** with a stable code `<module>.<snake_case>` (for example `identity.email_in_use`) and an English description for developers and logs. Codes are a contract with the frontend and are not renamed.
- **Endpoints turn an `Error` into ProblemDetails** with one shared helper: the `ErrorType` gives the status, the description becomes `detail`, and the code becomes the extension `code`. An endpoint's return type lists its answers (`Results<Created<…>, ProblemHttpResult>`).
- **The domain throws its rules with `DomainException.ThrowIf(condition, code, message)`** and does not use results. A `DomainException` carries a stable code in the same form as an `Error` (for example `stories.second_ai_writer`); the host's handler puts it in the 422 as the extension `code`, so clients see one ProblemDetails shape from both mechanisms.
- **Every error answer is ProblemDetails** (RFC 9457), using ASP.NET Core's built-in support. A 400 lists the invalid fields. A 500 carries only a trace id, never the exception's message or stack trace.

## Consequences

**Positive**
- An endpoint shows in its signature which answers it can give.
- Exceptions mean something went wrong: a broken rule or a bug, never normal program flow.
- Each domain rule is written once, in the aggregate that guards it, and the domain has no dependencies.
- The frontend gets a stable `code` to show a translated message, from results and domain rules alike.

**Negative**
- Two mechanisms side by side: results above the domain, exceptions in it.
- ErrorOr is a dependency of every Application and Infrastructure project.
- Every caller has to handle the result; an endpoint has one extra line to turn an error into an answer.

**Follow-up**
- With the first Stories endpoint: the status of "not your turn". A correct client can run into it (a lost answer and a retry, two devices), so it may need to be an expected outcome rather than a domain rule.
- With the first Stories endpoint: idempotency keys and optimistic concurrency (PostgreSQL `xmin`). A retried request after a lost response, or two changes at the same moment, can make a correct client reach a domain rule ("already a writer", "not a member"); the fix is to make retries and concurrent changes safe, not to change how the rule fails.
- With the first Stories endpoint: adding the code to `DomainException` and its existing `ThrowIf` calls.
- Where the shared helper from `Error` to ProblemDetails lives, with the Identity module's first use of it.
