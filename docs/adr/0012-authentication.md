# 0012. Authentication

- **Status:** Proposed
- **Date:** 2026-11-30

> **Summary.** In the context of an Identity module that must let users register, log in and stay logged in, while later services such as the Realtime gateway need to trust the same login, facing stolen tokens, scripts reading tokens in the browser and sessions that cannot be ended, we decided for ASP.NET Core Identity for users and passwords with our own endpoints issuing a short-lived JWT signed with ES256, plus a rotating refresh token per session in an httpOnly cookie, and against building password handling ourselves, Identity's built-in API endpoints or an external identity provider, to keep password handling in a proven library while the token flow stays ours and verifiable by other services, accepting more code of our own and a signing key to manage.

## Context

The first slice needs accounts: a writer in Stories stores the `UserId` of the person behind it ([ADR-0002](0002-data-ownership.md), [ADR-0010](0010-identifiers.md)). [ADR-0001](0001-solution-structure.md) plans an Identity module without a Domain project, because ASP.NET Core Identity provides the user model.

The previous version built everything itself (BCrypt, JWT, one refresh token per user, tokens in `localStorage`). The legacy inventory marks three parts of that for reassessment: building it ourselves, one refresh token per user (logging in on a second device logs out the first), and tokens readable by any script on the page.

The roadmap splits services off later, starting with the Realtime gateway. Those services have to check who a user is without calling Identity on every request.

## Considered options

1. **Users and passwords**
   - *Build it ourselves*, as in legacy: full control, but password hashing, lockout and their edge cases are ours to get right.
   - *ASP.NET Core Identity with its built-in endpoints* (`MapIdentityApi`): almost no code, but its tokens are opaque to anything but this application, refresh tokens are not stored (a single session cannot be revoked), and the request and response shapes are fixed.
   - *ASP.NET Core Identity for users, passwords and lockout, with our own endpoints and tokens.*
   - *An external identity provider* (Keycloak, Entra ID): common in enterprise setups, but an extra service to run, and it does not fit the Identity module of ADR-0001.
2. **Signing the access token:** a shared secret (HS256), where every service that can check a token can also forge one; or a key pair (ES256), where only Identity holds the private key.
3. **Where the browser keeps the tokens:** both in `localStorage`, as in legacy; or the access token in memory only and the refresh token in an httpOnly cookie that scripts cannot read.
4. **Refresh tokens:** one per user, stored on the user; or one per session, in a table of their own.

## Decision

- **ASP.NET Core Identity manages users, password hashing and lockout,** with its default settings. Its tables live in the `identity` schema and the user key is a `Guid`, so it fits `UserId` in other modules.
- **Our own endpoints** under `/api/auth`: `register`, `login`, `refresh` and `logout`. They use Identity's `UserManager` and `SignInManager`; the token handling is our code.
- **The access token is a JWT, signed with ES256.** Its subject (`sub`) is the user's id. It is valid for **15 minutes**. Only Identity holds the private key; services that check tokens get the public key.
- **The refresh token is random, one per session,** stored only as a SHA-256 hash in a sessions table in the `identity` schema. Logging in starts a session. Every refresh replaces the token with a new one and extends the session to **14 days** from that moment; there is no absolute limit. A refresh token that was already replaced is treated as stolen: presenting it revokes the whole session. Logout revokes the current session.
- **The browser keeps the access token in memory only.** `login` and `refresh` return it in the response body. The refresh token travels only in a cookie with `HttpOnly`, `Secure`, `SameSite=Strict` and `Path=/api/auth`, so scripts cannot read it, other sites cannot send it along, and it only reaches the auth endpoints. After a page reload, the frontend calls `refresh` to get a new access token.
- Lifetimes are configuration, not code.

## Consequences

**Positive**
- Password hashing and lockout come from a maintained library.
- Other services can check a token with the public key alone, and cannot create one.
- A stolen access token works for at most 15 minutes; a stolen refresh token is detected as soon as either party uses it after the other.
- Each device has its own session and can be logged out on its own.

**Negative**
- The token flow (issuing, rotation, revocation) is our own code and needs its own tests.
- A signing key pair has to be created, stored as a secret and eventually rotated.
- After logout, the access token stays valid until it expires, up to 15 minutes.
- Every refresh writes to the database.

**Follow-up**
- Storing the signing key locally and in Kubernetes, with the login endpoint.
- Key rotation (a key id in the token header) before a second service checks tokens.
- How the Realtime gateway receives the access token over WebSockets, which cannot carry an `Authorization` header from the browser.
- Status to *Accepted* once register, login, refresh and logout work.
