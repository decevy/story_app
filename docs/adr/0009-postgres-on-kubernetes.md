---
status: proposed
---

# PostgreSQL on Kubernetes with CloudNativePG

We run PostgreSQL through the CloudNativePG operator and its cluster chart, locally and in production. The Bitnami chart lost its free images in 2025, and a chart of our own would leave backups, failover and upgrades for us to build; the operator brings them, at the cost of an extra moving part and a dump and restore if we ever move away.
