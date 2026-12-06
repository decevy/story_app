---
status: accepted
---

# ASP.NET Core Identity with our own token flow

ASP.NET Core Identity manages users, password hashing and lockout, but our own endpoints issue a 15-minute JWT signed with ES256 and a rotating refresh token per session in an httpOnly cookie, so services split off later can verify tokens with the public key alone and each device can be logged out on its own. A refresh token that was already replaced is treated as stolen and revokes its whole session; the token flow is our own code to test, and the signing key ours to manage.

## Considered Options

- **Identity's built-in endpoints (`MapIdentityApi`)**: opaque tokens and no per-session revocation.
- **An external identity provider**: an extra service to run, outside the Identity module.
- **HS256**: every service that can check a token could also forge one.
- **Tokens in `localStorage`, one refresh token per user** (as in legacy): readable by any script, and a second device logs out the first.
