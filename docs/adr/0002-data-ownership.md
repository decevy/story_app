---
status: accepted
---

# Each module owns its data

All modules share one PostgreSQL database, but each module has its own schema and its own `DbContext`, and refers to other modules' data by ID only, without foreign keys across schemas. Data is the hardest boundary to untangle afterwards: this way a module's schema moves to its own database without rewriting queries, at the price of copied data (such as a display name) that lags behind until the event that updates it is handled.
