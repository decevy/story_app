# 0007. Runtime configuration for the frontend

- **Status:** Accepted
- **Date:** 2026-11-28

> **Summary.** In the context of the frontend from [ADR-0006](0006-frontend-workspace-and-tooling.md), facing settings that differ per environment (such as the API's address), we decided for a `config.json` that is fetched before the app starts, and against Angular's build-time `environment.ts` files and an app initializer, to deploy one build to every environment, accepting that a missing or broken file stops the app from starting.

## Context

The app runs locally, in test and in production, and each has its own API address. Angular's default puts such values into the bundle at build time, so every environment needs its own build. The app will be deployed as a container, where one image moving from test to production is the norm.

## Considered options

1. **Build-time `environment.ts` with `fileReplacements`.** Angular's default and type-safe, but one build per environment.
2. **`config.json` loaded in `provideAppInitializer`.** One build, but the values are only available after the initializer has run, and loading it needs `HttpClient` before the app is set up.
3. **`config.json` fetched before `bootstrapApplication`.** One build; the config is a plain value from the start, also for other providers. Error handling happens outside Angular.

## Decision

- `web/public/config.json` is fetched in `main.ts` (with `cache: 'no-cache'`) before `bootstrapApplication`.
- The result is checked by hand, unknown fields are dropped, and it is provided as `APP_CONFIG` (type `AppConfig`, in `src/app/core/config/`).
- `AppConfig` holds only `apiUrl`. An empty `apiUrl` means the API is on the same origin; locally the dev-server proxy (`web/proxy.conf.mjs`) forwards `/api` to the Host.
- If loading fails, the error is logged and the page shows a short message instead of a blank screen.
- New settings are added to `AppConfig` when a feature needs them.

## Consequences

**Positive**
- One build is deployed everywhere; only `config.json` differs.
- Specs and code read the config through a token, with no global state.

**Negative**
- One extra request before the app starts.
- A missing or invalid `config.json` stops the app; each deployment must provide one.
- The message for a failed start is plain text outside Angular, without translations.

**Follow-up**
- Add `hubUrl` (or a `/hubs` proxy path) when realtime is built.
- Decide how the deployment writes `config.json` when the hosting is set up.
