# Agent instructions — StoryApp

This repository is being **rebuilt from scratch**. Read `README.md` for the product idea, the target architecture and the roadmap.

## `legacy/` is reference only

- `legacy/` holds the previous version (also tagged `v0-legacy`). **Do not change, build or extend it.**
- You may read it to see how something worked before. When you port an idea, rewrite it in the new structure. Don't copy whole files.
- Parts of the legacy code come from the chat-app era (typing indicators, user search, system passages, writer management, Redis without a function). Don't treat them as requirements. Every feature is reassessed before it comes back.
- The old docs (`legacy/AGENTS.md`, `legacy/storyapp-ng/SPEC.md`, the `roadmap` skill under `legacy/.claude/`) describe the old code, not the new one.
- `legacy/` is removed once the new version has taken over everything worth keeping.

## How we work

- **The owner decides the design and reviews every ticket.** Design is settled before building (`/grill-with-docs`, `/to-spec`, `/to-tickets`). Leave `TODO`s for the owner only when the owner asks for them, each with a short hint.
- **The agent commits; the owner pushes.** When a ticket is built (`/implement` or otherwise), commit the work yourself: don't leave it uncommitted for the owner. Sub-tickets share their parent ticket's branch; commit there, never on `main`. The owner reviews the commits and decides when to push or open a PR.
- **Language:** talk with the owner in Dutch, in every skill: questions, rounds, reports and review findings. Linear tickets are Dutch too. Code, comments, commit messages, docs and `GLOSSARY.md` stay English.
- **Branches** are named `<type>/<slug>` (`feature/health-endpoint`, `bug/token-refresh`).
- **ADRs** follow the domain-modeling skill's format and bar. Every ADR carries `status` frontmatter (`proposed`, `accepted`, `deprecated` or `superseded by ADR-NNNN`); a superseded ADR stays, pointing at its successor.
- **Create folders, projects, base classes and abstractions when real code first needs them.**

## Conventions

Each part of the repo has its own: `src/AGENTS.md` (backend), `tests/AGENTS.md` (.NET tests), `web/AGENTS.md` (frontend). One rule holds for all .NET code: the build treats warnings as errors, and a rule that doesn't fit a part of the code is switched off for that part in `.editorconfig`, with a comment saying why.

## Agent skills

### Issue tracker

Issues live in Linear (team Decevy, project Story App), through the Linear MCP tools. See `docs/agents/issue-tracker.md`.

### Triage labels

The five default labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`), in Linear's `triage` label group. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.
