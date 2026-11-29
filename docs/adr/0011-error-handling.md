# 0011. Error handling

- **Status:** Accepted
- **Date:** 2026-11-29

> **Summary.** In the context of a domain that guards both the shape of its input and the rules of the story, facing errors that are either a user running into a rule or a bug, we decided for three kinds of error (malformed input checked by the API, story rules as `DomainException`, everything else a bug), answered as ProblemDetails with 400, 422/409 and 500, and against one exception for all domain errors or story rules repeated in the API, to keep each story rule in one place and let a 500 always mean a bug, accepting that the domain throws for an outcome a user can expect.

## Context

The Stories domain ([ADR-0010](0010-identifiers.md) and the `Story` aggregate) rejects two different things. Some input is wrong in any app: a null or empty text, an unknown enum value such as `(Seam)99`. Other requests are well-formed but break a rule of the story: writing out of turn, a second AI writer, a writer who is not a member. A user without any bug in the client can run into the second kind, for example with two open tabs, or when the AI was faster. The API needs to tell the two apart, and both apart from real bugs.

## Considered options

1. **One exception for every domain error,** mapped to 400. Simple, but a bug in our own code then looks like a user error and never shows up as a 500.
2. **Story rules only in the domain when a check beforehand can't be reliable** (only "not your turn"); all other rules checked by the API and guarded in the domain with `ArgumentException`. Keeps `DomainException` rare, but every story rule (one AI, a human writer, no user twice) is written twice, in the API and in the domain.
3. **Every story rule is a `DomainException`; the API checks only the shape of the input.** Each rule lives in one place. Its drawback is that the domain needs a way to tell 409 from 422.
4. **Result objects instead of exceptions** (`Result<Passage>`). Makes the failure visible in the signature, but every caller has to unpack it, and C# has no built-in type for it.

## Decision

We take option 3. The question for each check is: *is this a rule of the story, or would it be wrong in any app?*

| Kind | Example | Domain | API answer |
|---|---|---|---|
| Malformed input | null, empty text or title, unknown enum value, passage number below 1 | standard exception (`ArgumentException`, `ArgumentNullException`, `ArgumentOutOfRangeException`) | **400**, from the API's own validation, before the domain is called |
| Story rule | not your turn, second AI writer, no human writer, user twice, not a member, first seam not inline | `DomainException` | **422** by default; **409** when the state changed while the user was busy (not your turn) |
| Anything else | a null reference, a failing database | whatever is thrown | **500** |

- **The API validates the shape of every request** and answers 400 before the domain is called. The domain still guards that shape, but reaching such a guard means the API missed a check, so `ArgumentException` is a bug and maps to **500, not 400**.
- **The domain throws story rules with `DomainException.ThrowIf(condition, message)`.** The message is English text for developers and logs.
- **Every error answer is ProblemDetails** (RFC 9457), using ASP.NET Core's built-in support. A 400 lists the invalid fields. A 500 carries only a trace id, never the exception's message or stack trace.

## Consequences

**Positive**
- Each story rule is written once, in the aggregate that guards it.
- A 500 always means a bug, so the logs show what needs fixing.
- An honest user gets a clear 409 or 422 instead of a generic error.

**Negative**
- The domain throws for an outcome a user can expect, such as "not your turn".
- With one `DomainException`, the API cannot yet tell 409 from 422.

**Follow-up**
- With the first API endpoint: how the domain marks a 409 (a subclass or a code on `DomainException`), and a stable code per rule so the frontend can show a translated message.
- With the first API endpoint: the validation library for request shapes (for example FluentValidation, or the built-in validation).
- With the first use case: not found (404) and not allowed (403), which belong to the Application layer, not the domain.
