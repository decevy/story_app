# Frontend conventions

- Specs use Testing Library and assert what the user sees.
- A lint rule that doesn't fit is switched off in `eslint.config.js`, with a comment saying why.
- Per-environment settings go in `AppConfig` (`src/app/core/config/`), read from `config.json` at startup.
