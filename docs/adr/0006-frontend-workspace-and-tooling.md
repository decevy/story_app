# 0006. Frontend workspace and tooling

- **Status:** Accepted
- **Date:** 2026-11-28

> **Summary.** In the context of starting the frontend for the solution from [ADR-0001](0001-solution-structure.md), facing tooling choices that every component inherits, we decided for one Angular app in `web/` (zoneless, standalone, strict), Tailwind 4 through PostCSS, type-aware ESLint with Prettier, and Vitest with Testing Library, and against a workspace with several projects, SCSS and Karma/Jasmine, to start on Angular's current defaults and keep reviews about content, accepting strict lint rules that sometimes need a deliberate exception.

## Context

The previous frontend (`legacy/storyapp-ng`) is not carried over; the [legacy inventory](../legacy-inventory.md) lists which of its tooling is kept. The new app needs a place in the repository and a toolchain before the first feature is written, because these choices are expensive to change once there are many components.

## Considered options

1. **Location: `web/` in the root, or next to the .NET code under `src/`.** `web/` keeps the npm and .NET toolchains apart; `src/` would mix `package.json` and `.csproj` folders.
2. **Styling: Tailwind 4 with plain CSS, or SCSS.** Tailwind 4 is configured in CSS itself (`@import 'tailwindcss'`, `@theme`), so SCSS adds a compiler without a need.
3. **Lint: angular-eslint's recommended rules, or the type-aware strict set.** The strict set catches more (unsafe `any`, floating promises) and is cheap to adopt while there is almost no code.
4. **Unit tests: Vitest or Karma/Jasmine.** Vitest is the default of the Angular CLI and runs in jsdom without a browser.

## Decision

**Workspace**
- One Angular app, **`storyapp-web`**, in **`web/`**: zoneless, standalone components, signals, strict TypeScript, no SSR, component prefix `app`.
- Routing is on from the start; the shell is only a `<router-outlet>`.

**Styling**
- **Tailwind 4** through `@tailwindcss/postcss` (`web/.postcssrc.json`); plain CSS, no SCSS.
- No theme tokens, UI font or utilities yet; they follow from the new design.

**Lint and format**
- **ESLint** with `typescript-eslint`'s `strictTypeChecked` and `stylisticTypeChecked`, angular-eslint's recommended and accessibility rules, `prefer-signals` and `no-uncalled-signals`.
- One import order (`simple-import-sort`) and inline type imports.
- **Prettier** (width 100, single quotes, Tailwind class sorting) formats everything; `eslint-config-prettier` switches off rules that would fight it.
- A rule that does not fit is switched off in `eslint.config.js` with a comment saying why.

**Tests**
- **Vitest** through the Angular CLI (`ng test`) in jsdom, with **Testing Library** so specs are about what the user sees.

## Consequences

**Positive**
- `npm run lint`, `npm test` and `npm run build` check everything; CI can run the same commands.
- Formatting and import order never come up in review.

**Negative**
- The strict lint rules sometimes reject code that is fine; switching a rule off is a deliberate change.
- `@testing-library/angular` follows Angular releases with some delay.

**Follow-up**
- Folder layout (`core`, `shared`, `features`), path aliases and lint rules that guard the boundaries between them are decided with the first feature.
- Coverage is added together with CI.
