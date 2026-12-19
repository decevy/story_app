# StoryApp

A collaborative storytelling app. Two people and an AI writer take turns, round-robin, writing one story. The result reads like a single page of a book: you can't tell who wrote which passage.

Later, stories stop being islands. Characters, places and objects can return in other stories, stories can break through into each other (crossovers), and at mirror times like 17:17 the world itself sometimes intervenes.

> **Status: restart.** The first version (a chat app that turned into this story app) lives in [`legacy/`](legacy/) and under the git tag `v0-legacy`. It serves as a reference only. The app is being rebuilt step by step in this repository, one small, reviewed step at a time.

## Stack

- **Backend:** ASP.NET Core, EF Core, PostgreSQL (pgvector later on)
- **Frontend:** Angular (zoneless, signals)
- **Real-time:** SignalR, with a Redis backplane once it runs on multiple instances
- **Messaging:** a message broker (RabbitMQ, Azure Service Bus or Redis Streams; not decided yet, see the ADRs)
- **Runtime:** containers on Kubernetes (Helm, KEDA), with `kind` locally and in CI

## Target architecture

Built incrementally: a modular monolith first, then services are split off where a split has a real reason. Every split is recorded in an ADR (architecture decision record).

| Service | Responsibility | Why it is separate |
|---|---|---|
| **Story API** | Stories, passages, turn order, writers, auth | The source of truth; the core of the domain |
| **Realtime gateway** | SignalR connections, live passages, "X is writing…" | Long-lived connections scale differently from request/response |
| **AiWorker** | Writes the AI's turns | Slow, external, rate-limited; scales on queue length |
| **Lore** (Api + Worker) | Characters, places, objects, rules and the relations between them, across stories | Data that spans stories; processing can be asynchronous |
| *Later:* Translation, Crossover, Omens | Writing together across languages, stories that break into each other, events at mirror times | See the roadmap |

## Roadmap

Planning and tasks live in a private tracker. In broad strokes:

1. **Foundation**: repo, solution structure, local dev environment, CI
2. **First slice**: you and the AI write a story together, round-robin
3. **Containers & Kubernetes**: Dockerfiles, Helm, `kind` in CI
4. **Writing together**: a second human, real-time
5. **Event-driven + AiWorker**: message broker, outbox, the first split-off service
6. **Lore**: a shared memory across stories
7. **Later**: translation, crossovers, omens

## Local development

Dependencies run in a local Kubernetes cluster (kind), deployed with the same Helm charts as production and driven by Tilt. The service you work on runs on your machine, from the IDE. See [ADR-0008](docs/adr/0008-local-dev.md) and [ADR-0009](docs/adr/0009-postgres-on-kubernetes.md).

**Prerequisites:** [Docker](https://docs.docker.com/get-started/get-docker/), [kind](https://kind.sigs.k8s.io/docs/user/quick-start/#installation), [Helm](https://helm.sh/docs/intro/install/), [Tilt](https://docs.tilt.dev/install.html) and [kubectl](https://kubernetes.io/docs/tasks/tools/), plus the [.NET SDK](https://dotnet.microsoft.com/download) from `global.json` and Node.js from `web/.nvmrc`. Install them however you like.

**Start**

```sh
kind create cluster --config deploy/kind/cluster.yaml   # once; creates the cluster "storyapp"
tilt up                                                 # deploys Postgres; press space for the Tilt UI
```

Postgres is then on `localhost:5432`, database `storyapp`, user `storyapp`, password `local-dev-only`. This login only exists in the local cluster.

```sh
psql "postgresql://storyapp:local-dev-only@localhost:5432/storyapp"
```

**Database schema**

Each module has its own migrations. In Development the host applies every module's pending migrations when it starts, so after pulling new migrations, starting the API is enough. Outside Development it never migrates.

To add a migration, or to update the database without starting the host, install the `dotnet ef` tool once and point it at the module's Infrastructure project and `DbContext` (the host knows every module's, so `--context` is required). For Stories:

```sh
dotnet tool restore   # once; installs dotnet-ef from dotnet-tools.json
dotnet ef migrations add <Name> --context StoriesModuleDbContext --project src/Modules/Stories/StoryApp.Modules.Stories.Infrastructure --startup-project src/StoryApp.Host
dotnet ef database update --context StoriesModuleDbContext --project src/Modules/Stories/StoryApp.Modules.Stories.Infrastructure --startup-project src/StoryApp.Host
```

For Identity, use `--context IdentityModuleDbContext` and its Infrastructure project.

**Signing key for access tokens**

Identity signs access tokens with a private EC key (ES256, [ADR-0012](docs/adr/0012-authentication.md)). `appsettings.Development.json` holds a fixed key that is only valid on developer machines. Anywhere else, create a key and supply it as the setting `Identity:AccessTokens:SigningKey`, in Kubernetes from a Secret as the environment variable `Identity__AccessTokens__SigningKey`:

```sh
openssl ecparam -name prime256v1 -genkey -noout   # prints the key in PEM
```

Whatever checks tokens (the Host, later other services) gets only the public half, as `Authentication:Jwt:PublicKey` (not a secret):

```sh
openssl ec -pubout -in signing-key.pem   # the public key of a key saved as signing-key.pem
```

**The AI writer's model**

The AI writer calls a model through [OpenRouter](https://openrouter.ai)'s OpenAI-compatible API. The app needs two settings, and won't start without the model:

- `AiWriting:Model`: the OpenRouter model id, such as `anthropic/claude-sonnet-5.5`. There is no default: choose it deliberately.
- `AiWriting:ApiKey`: an OpenRouter API key, a secret. Give the key a credit limit in OpenRouter: that is what caps the cost. Without a key the app starts, but the AI writer cannot write.

On your machine, keep both in user secrets; anywhere else, supply them as environment variables (`AiWriting__Model`, `AiWriting__ApiKey`), the key in Kubernetes from a Secret:

```sh
dotnet user-secrets --project src/StoryApp.Host set AiWriting:Model anthropic/claude-sonnet-5.5
dotnet user-secrets --project src/StoryApp.Host set AiWriting:ApiKey <your OpenRouter key>
```

The instructions the model gets live in [`writer.md`](src/Modules/AiWriting/StoryApp.Modules.AiWriting.Application/Prompts/writer.md). The tests use a fake model, except one smoke test against the real provider: CI leaves it out, and it skips itself without a key. Run it by hand with `dotnet test --project tests/Modules/AiWriting/StoryApp.Modules.AiWriting.IntegrationTests --filter-trait "Category=Smoke"`.

**Run the app**

- Host: start `src/StoryApp.Host` from the IDE (F5, profile `http`), or `dotnet run --project src/StoryApp.Host`. It listens on `http://localhost:5080`.
- Frontend: `cd web && npm install && npm start`, then open `http://localhost:4200`. Calls to `/api` are proxied to the Host.

**Look around:** the Tilt UI only shows what the `Tiltfile` deploys. For the whole cluster (all namespaces, pods, logs, events), [k9s](https://k9scli.io/topics/install/) is a handy optional extra; it uses the current kubectl context (`kind-storyapp`).

**Stop**

```sh
tilt down                             # removes what Tilt deployed, including the database
kind delete cluster --name storyapp   # removes the cluster itself
```

## Repository layout

```
src/              .NET host and modules
tests/            .NET test projects
web/              the Angular frontend
deploy/           local cluster config and Helm values
docs/adr/         architecture decision records
.github/          CI workflows
legacy/           the previous version (read-only, reference)
StoryApp.slnx     the .NET solution
dotnet-tools.json .NET tools for this repo (dotnet ef)
Tiltfile          local development: what `tilt up` deploys
README.md         this file
AGENTS.md         instructions for coding agents
```

New folders are added as soon as real code needs them.
