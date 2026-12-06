---
status: proposed
---

# Local development runs on kind with the production Helm charts, driven by Tilt

Production will be Kubernetes (k3s) deployed with Helm charts, so locally the dependencies run in a kind cluster from the same charts, deployed by Tilt, while the service being worked on runs from the IDE. That keeps one description of each dependency instead of a second one that drifts, at the price of five tools to install and Kubernetes knowledge from day one.

## Considered Options

- **docker-compose** and **.NET Aspire**: each a second description next to the Helm charts.
- **minikube**: runs in a VM by default, while CI usually uses kind.
