---
status: proposed
---

# Modules talk through PublicApi interfaces and integration events on our own bus

A module asks another module a question through an interface in that module's PublicApi, and announces what happened as an event in its IntegrationEvents project, published through our own `IEventBus` that runs in-process until a message broker arrives. The Application layer publishes after saving and the domain raises no events, so there is one kind of event and Domain depends on nothing; until an outbox comes with the broker, an event can be lost if the application stops between saving and publishing.

## Considered Options

- **A broker from the start**: an extra service to run before any module has split off.
- **MediatR notifications**: in-process only, so moving to a broker would mean changing every module instead of swapping one implementation.
- **Separate domain and integration events**: the domain would raise events and so depend on an event abstraction.
