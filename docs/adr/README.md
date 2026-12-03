# Architecture decision records

Structural decisions are recorded here, one decision per file.

| ADR | Title | Status |
|---|---|---|
| [0000](0000-architecture-decision-records.md) | Architecture decision records | Proposed |
| [0001](0001-solution-structure.md) | Solution structure for the modular monolith | Accepted |
| [0002](0002-data-ownership.md) | Data ownership per module | Accepted |
| [0003](0003-module-communication.md) | Communication between modules | Accepted |
| [0004](0004-test-strategy.md) | Test strategy | Accepted |
| [0005](0005-toolchain-and-test-tooling.md) | Toolchain and test tooling | Proposed |
| [0006](0006-frontend-workspace-and-tooling.md) | Frontend workspace and tooling | Accepted |
| [0007](0007-frontend-runtime-configuration.md) | Runtime configuration for the frontend | Accepted |
| [0008](0008-local-dev.md) | Local development environment | Proposed |
| [0009](0009-postgres-on-kubernetes.md) | PostgreSQL on Kubernetes with CloudNativePG | Proposed |
| [0010](0010-identifiers.md) | Identifiers | Accepted |
| [0011](0011-error-handling.md) | Error handling | Proposed |
| [0012](0012-authentication.md) | Authentication | Proposed |
| [0013](0013-module-registration.md) | Module registration | Proposed |
| [0014](0014-ef-core-conventions.md) | EF Core conventions | Accepted |
| [0015](0015-application-services.md) | Application services | Accepted |
| [0016](0016-minimal-apis.md) | Minimal APIs | Proposed |

## Rules

How we write and change ADRs, and what their status means, is itself a decision: see [ADR-0000](0000-architecture-decision-records.md). In short:

- **An ADR always describes the current decision.** To change it, edit it and add a dated line under `## History`.
- **One decision per ADR, about one page.** A new ADR is for a new subject only.
- **Numbers are assigned in order** and never reused. The file name is `NNNN-short-title.md`.
- **Status** is *Proposed* (in use, still learning), *Accepted* (has held up in real code), *Superseded by ADR-NNNN* (merged into another ADR) or *Deprecated*.

## Template

```markdown
# NNNN. Title

- **Status:** Proposed
- **Date:** YYYY-MM-DD

> **Summary.** In the context of <situation>, facing <concern>, we decided for <option>
> and against <other options>, to achieve <goal>, accepting <downside>.

## Context

What is going on, and why a decision is needed now.

## Considered options

1. **Option A.** What it is, its main advantage and drawback.
2. **Option B.** …

## Decision

What we do, specific enough to act on.

## Consequences

**Positive**
- …

**Negative**
- …

**Follow-up**
- Work or decisions that follow from this one.

## History

- YYYY-MM-DD: what changed, and why. (Only once the decision changes.)
```
