---
status: accepted
---

# Frontend configuration is fetched at runtime, not built in

The frontend fetches `config.json` in `main.ts` before `bootstrapApplication`, instead of using Angular's build-time `environment.ts` files, so one build (one container image) moves from test to production with only `config.json` differing. A missing or broken `config.json` stops the app from starting, so every deployment must provide one.
