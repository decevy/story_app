---
status: accepted
---

# A project per layer per module

The backend is a modular monolith whose modules must later split off as services (Realtime gateway, AiWorker, Lore), so each module is split into layer projects (Domain, Application, Infrastructure, Api), limited to the layers it actually has, under a thin host; other modules may reference only its PublicApi and IntegrationEvents projects. The compiler then guards the module and layer boundaries, and a split costs a host project and an image instead of untangling hidden dependencies, at the price of many projects.

## Considered Options

- **One API project with a folder per module**: boundaries by agreement only; nothing fails when one is crossed.
- **One project per module**: guards module boundaries, but not the layers inside a module.
- **One `StoryApp.Common` for every layer**: shared Api code would drag ASP.NET Core into every Application project, so shared code is a Common project per layer.
