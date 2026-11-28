# 0009. PostgreSQL on Kubernetes with CloudNativePG

- **Status:** Proposed
- **Date:** 2026-11-28

> **Summary.** In the context of the Kubernetes setup from [ADR-0008](0008-local-dev.md), facing the need for a PostgreSQL that runs the same locally and on our own server, we decided for the CloudNativePG operator and its cluster chart, and against the Bitnami chart, a chart of our own and other community charts, to get backups, failover and upgrades without building them ourselves, accepting an operator as an extra moving part.

## Context

The app needs PostgreSQL locally now and in production later, on our own server. The database must be described once, as a Helm chart, with values per environment. The best-known chart, Bitnami's, no longer comes with free images since 2025. Production holds real data, so backups and restores matter more than a minimal setup.

## Considered options

1. **Bitnami chart.** Well known, but without maintained free images.
2. **Our own small chart** (StatefulSet, Service, Secret, official `postgres` image). Every line is ours to read, but backups, upgrades and failover would have to be built later.
3. **Another community chart.** Little work, but depends on a single maintainer.
4. **CloudNativePG.** A CNCF project: an operator that runs PostgreSQL from a short `Cluster` description, with backups to object storage, failover and upgrades built in.

## Decision

- The operator is installed from the `cnpg/cloudnative-pg` chart into namespace `cnpg-system`.
- The database is the `cnpg/cluster` chart, release `postgres` in namespace `storyapp`. Chart versions are pinned; raising them is a deliberate change.
- PostgreSQL 18. One database, `storyapp`, owned by the role `storyapp`, whose password comes from the basic-auth Secret `postgres-app`.
- Shared settings are in `deploy/postgres/values.yaml`. Locally (`values-local.yaml`): one instance, 1 Gi, no PodDisruptionBudget, and a NodePort Service to the primary for `localhost:5432` (see ADR-0008).
- Locally the Secret is a fixed development login in the repo (`deploy/postgres/secret-local.yaml`). In production the password is generated and kept outside the repo.

## Consequences

**Positive**
- Backups, restores, failover and minor upgrades come with the operator.
- The same chart and shared values locally and in production.

**Negative**
- An operator and its CRDs to understand and keep up to date; one extra pod locally.
- Moving to another setup later means a dump and restore of the data.

**Follow-up**
- Production values: instances, storage, backups to object storage, and whether to keep superuser access enabled.
- A separate role for migrations, if the API should get fewer rights than the schema owner.
