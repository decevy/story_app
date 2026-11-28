# 0008. Local development environment

- **Status:** Proposed
- **Date:** 2026-11-28

> **Summary.** In the context of an app that will run on Kubernetes (k3s on our own server), facing the need to run its dependencies locally, we decided for a kind cluster with the same Helm charts as production, driven by Tilt, and against docker-compose, .NET Aspire and minikube, to keep one description of how the app is deployed, accepting more tools and a heavier setup than plain containers.

## Context

The Host needs PostgreSQL now, and later more dependencies. Production will be Kubernetes on our own server, deployed with Helm charts. If local development uses a different description (a compose file, an Aspire AppHost), every dependency is described twice and the two drift apart. Integration tests already use throwaway containers ([ADR-0004](0004-test-strategy.md)); this decision is about running the app by hand while developing.

## Considered options

1. **docker-compose.** Simple and well known, but a second description next to the Helm charts, and nothing like Kubernetes.
2. **.NET Aspire.** Good IDE integration and a dashboard, but the AppHost is its own orchestration model; production would still need Helm charts, so again two descriptions.
3. **minikube + Helm + Tilt.** Real Kubernetes, but runs in a VM by default, and CI usually uses kind, so local and CI would differ.
4. **kind + Helm + Tilt.** Real Kubernetes in Docker containers, the same tool locally and in CI. Tilt deploys the charts and shows their status in one place.

## Decision

- The local cluster is kind, described in `deploy/kind/kind-config.yaml` (cluster `storyapp`, context `kind-storyapp`, one node).
- Dependencies are Helm charts under `deploy/`. `values.yaml` is shared by every environment; `values-local.yaml` holds the local overrides, and production gets its own values file.
- The `Tiltfile` in the root deploys everything with `helm_resource` (a real Helm release, as in production) and refuses any context other than `kind-storyapp`. `tilt up` starts, `tilt down` removes.
- The service being worked on runs outside the cluster, from the IDE (F5, breakpoints as usual), and reaches its dependencies on `localhost`.
- Dependencies are exposed to the host with a NodePort Service (local values only) and an `extraPortMappings` entry in the kind config, bound to `127.0.0.1`. Not with `kubectl port-forward`: it stops for good on the first failed connection, which happens on every closed SSL connection to Postgres.
- Required tools (Docker, kind, Helm, Tilt, kubectl) are listed in the README; how they are installed is up to each developer.

## Consequences

**Positive**
- One description of each dependency, the same locally and in production.
- Problems with charts and values show up locally, before the server.
- One command to start everything.

**Negative**
- Five tools to install, and more memory than plain containers.
- A new host port needs a change to the kind config and a new cluster.
- Kubernetes knowledge is needed from day one.

**Follow-up**
- Running a service inside the cluster during development (mirrord, or a local image registry with ctlptl) once there are several services.
- Pin the kind node image to the Kubernetes version of the production k3s once that is known.
- The production setup itself (k3s, GitOps, DNS) is a separate decision.
