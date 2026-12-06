# Legacy inventory

What the previous version in `legacy/` (tag `v0-legacy`) contains, and what we do with each part before rebuilding.

> A snapshot from the start of the rebuild. Where it disagrees with `GLOSSARY.md`, the ADRs or the code, those win.

Each part gets one decision:

- **Keep**: the idea comes back. It is rebuilt in the new structure, not copied.
- **Reassess**: the idea may come back, but only after a fresh decision (usually in the ticket or ADR that builds it).
- **Drop**: it does not come back.

Parts are grouped by function, backend and frontend together. Layering and repositories are already decided in [ADR-0001](adr/0001-solution-structure.md) and [ADR-0002](adr/0002-data-ownership.md), so this document does not repeat them.

Paths are relative to `legacy/`: `StoryApp/` is the .NET backend, `storyapp-ng/` the Angular frontend.

## Domain

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Story | `StoryApp/StoryApp.Core/Entities/Story.cs`, `Dtos/StoryDto.cs`, `storyapp-ng/src/app/core/models/story.ts` | Keep | The story is the core aggregate; name, description and creator come back, with passages owned by the story. |
| Private stories (`IsPrivate`) | `Entities/Story.cs`, `Dtos/StoryDto.cs` | Reassess | A visibility flag fits a shared-story app, but who may read a story is not decided yet. |
| Passage | `Entities/Passage.cs`, `Dtos/PassageDto.cs`, `models/story.ts` | Keep | One writer's turn in the story, ordered, with a seam before it; this is what round-robin writing produces. |
| PassageSegment | `Entities/PassageSegment.cs`, `Dtos/PassageSegmentDto.cs`, `models/story.ts` | Keep | Ordered text fragments with a seam after each one let a single turn carry paragraph and section breaks. |
| Seam (Inline, Paragraph, Section, MajorSection, Chapter) | `Entities/Seam.cs`, `models/story.ts` | Keep, without MajorSection | The seam is what makes the result read like a book instead of a chat log. MajorSection is dropped: Section covers every scene break, since chapters can be short. |
| Naming: Passage/Segment vs Beat/Pulse | — | Keep | Decided: Passage and Segment stay; Beat/Pulse is dropped. Both names came up in design talks, but only Passage/Segment exists in the code and reads naturally. |
| Passage edited/deleted events | `Dtos/PassageEditedDto.cs`, `Dtos/PassageDeletedDto.cs` | Drop | A turn is final once written; editing or removing it after the next writer has continued would change the story under them. |
| Writer (story membership) | `Entities/Writer.cs`, `Dtos/WriterDto.cs`, `models/story.ts` | Keep | A story needs to know who takes part, in which order, including the AI writer; the shape changes because turn order is new. |
| StorySummary (list item with writer count and last passage) | `Dtos/StorySummaryDto.cs`, `models/story.ts` | Reassess | A list view needs a summary, but its fields follow from the new story list screen, not from the chat-style "last message". |
| User | `Entities/User.cs`, `Dtos/UserDto.cs`, `models/user.ts` | Keep | Accounts come back, split across modules: credentials in Identity, a display name copy in Stories ([ADR-0002](adr/0002-data-ownership.md)). |
| Presence (`IsOnline`, `LastSeen`, `UserPresenceDto`, `UserStatusChangedDto`) | `Entities/User.cs`, `Dtos/UserPresenceDto.cs`, `Dtos/UserStatusChangedDto.cs` | Reassess | Knowing whose turn it is matters; showing who is online is a chat-app habit and only returns if turns need it. |
| Typing indicator and story join/leave events | `Dtos/TypingIndicatorDto.cs`, `Dtos/StoryEventDto.cs` | Reassess | In this form a chat-app leftover, but a "writer is working on their turn" signal may be useful while waiting; decided with the realtime design. |
| Email in embedded user and writer DTOs | `Dtos/UserDto.cs`, `Dtos/WriterDto.cs`, `models/user.ts` | Drop | Other writers' email addresses don't belong in story payloads. |
| Integer ids | all entities | Reassess | Fine in one database, but ids that cross module boundaries may be better as GUIDs; decided with the domain model. |
| Model helpers (`sortedPassageSegments`, `passageText`, `lastPassageSeam`) and their spec | `models/story.ts`, `models/story.spec.ts` | Keep | Small, tested helpers the reader and composer need; rewritten next to the new models. |

## Auth

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Self-built auth (JWT signing, BCrypt password hashing) | `StoryApp/StoryApp.Services/AuthService.cs`, `StoryApp.Core/Interfaces/IAuthService.cs`, `StoryApp.Api/Program.cs` (JWT bearer setup) | Reassess | Building it ourselves, ASP.NET Core Identity or an external provider is a structural choice for the Identity module and gets its own decision. |
| Auth endpoints (register, login, refresh, logout) | `StoryApp.Api/Controllers/AuthController.cs` | Keep | These four flows come back in some form whatever the auth choice; their shape follows from it. |
| Register and login requests, login response | `StoryApp.Core/Dtos/Requests/{Register,Login,RefreshToken}Request.cs`, `Dtos/Responses/LoginResponse.cs`, `storyapp-ng/src/app/core/auth/auth-dtos.ts` | Keep | The fields (username, email, password, tokens) are what any login needs; rewritten with the endpoints. |
| One refresh token per user, stored on `User` | `Entities/User.cs`, `Services/AuthService.cs` | Reassess | Logging in on a second device logs out the first; a token per session would fix that. |
| Refresh token rotation and hashed storage (SHA-256) | `Services/AuthService.cs` | Keep | Rotating on every refresh and never storing the raw token is sound practice for any token-based setup. |
| Tokens in localStorage | `storyapp-ng/src/app/core/auth/token-store.ts` | Reassess | Readable by any script on the page (XSS); an httpOnly cookie for the refresh token is the alternative. |
| Interceptor with one shared refresh on concurrent 401s | `core/auth/auth-interceptor.ts`, `core/auth/skip-auth-refresh.ts` | Reassess | Needed with bearer tokens, but whether and how depends on the auth choice above. |
| Auth service and route guard | `core/auth/auth-service.ts`, `core/auth/auth-guard.ts` | Keep | The frontend needs one place that knows who is logged in and a guard for protected routes. |
| JWT decoding in the browser | `core/auth/jwt.ts` | Keep | Reading expiry and user claims client-side avoids a round trip; rewritten with the auth service. |
| Login and register pages, auth card | `storyapp-ng/src/app/features/auth/{login-page,register-page,auth-card}` | Keep | The screens themselves are needed; restyled in the new look. |
| Current user (`GET /users/me`) | `Controllers/UsersController.cs`, `Dtos/Responses/CurrentUserResponse.cs`, `models/user.ts` (`UserProfile`) | Keep | The app needs to fetch the logged-in user after a reload. |
| Profile editing (`PUT /users/me`) | `Controllers/UsersController.cs`, `Dtos/Requests/UpdateUserRequest.cs`, `models/user.ts` (`UpdateProfileRequest`) | Reassess | Changing username or email is not needed for the first milestone. |
| Specs for auth service, interceptor, guard, token store, JWT and pages | `core/auth/*.spec.ts`, `features/auth/**/*.spec.ts` | Keep | They describe the expected behaviour and are a checklist for the rebuild, not code to copy. |

## Stories and passages

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Create, list and get stories | `StoryApp.Api/Controllers/StoriesController.cs`, `StoryApp.Services/StoryService.cs`, `Dtos/Requests/CreateStoryRequest.cs` | Keep | Without creating and reading stories there is no app. |
| Update and delete stories | `Controllers/StoriesController.cs`, `Dtos/Requests/UpdateStoryRequest.cs` | Reassess | Who may change or remove a shared story is not decided yet. |
| Writer management (add and remove writers) | `Controllers/StoriesController.cs` (`/writers`), `Dtos/Requests/AddWriterRequest.cs` | Drop | Adding someone to a conversation is a chat-app pattern; how people join a story with a turn order is new design. |
| User search and listing (`/users/search`, `GET /users`, `GET /users/{id}`) | `Controllers/UsersController.cs`, `Services/UserService.cs`, `models/user.ts` (`UserSearchResult`) | Drop | Only existed to find people to add as writers. |
| Passages endpoint with pagination | `Controllers/StoriesController.cs` (`/passages`), `Dtos/Responses/PaginatedResponse.cs`, `models/api.ts` (`PaginatedResponse`) | Reassess | A story read as a book may load whole, or per chapter, rather than in pages of 50. |
| Repositories and their interfaces | `StoryApp.Infrastructure/Repositories/*`, `StoryApp.Core/Interfaces/I*Repository.cs` | Drop | Replaced by a repository per aggregate and a query interface per screen ([ADR-0002](adr/0002-data-ownership.md)). |
| Query builders and `QueryableExtensions` | `StoryApp.Core/QueryBuilders/*`, `Core/Extensions/QueryableExtensions.cs` | Drop | Same reason: include variants move to the read side of ADR-0002. |
| Unused service interfaces and request (`IPassageService`, `IPresenceService`, `SendPassageRequest`) | `Core/Interfaces/`, `Dtos/Requests/SendPassageRequest.cs` | Drop | Nothing implements or uses them. |
| `StoryDbContext` and the `InitialCreate` migration | `StoryApp.Infrastructure/Data/StoryDbContext.cs`, `Infrastructure/Migrations/*` | Drop | Each module gets its own DbContext, schema and migrations ([ADR-0002](adr/0002-data-ownership.md)). |
| Database seeder | `Infrastructure/Data/StoryDbSeeder.cs` | Reassess | Seeding test and demo data comes back, but how (per module, at startup or as a tool) is its own decision. |
| Stories API client and store | `storyapp-ng/src/app/features/story/data-access/*` | Keep | The frontend needs one client and one state holder for stories; rewritten against the new endpoints. |
| Story list | `features/story/story-list/*` | Keep | Picking a story to read or continue is a core screen. |
| Story page and empty state | `features/story/story-page/*`, `features/story/no-story-selected/*` | Keep | The page that hosts reader and composer, plus a sensible empty state. |
| Story layout (sidebar with the list) | `features/story/story-layout/*` | Reassess | The sidebar-plus-conversation layout comes from the chat app. |

## Writing and reading

Paths are relative to `storyapp-ng/src/app/features/story/`.

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Composer keyboard model (Enter adds structure, hold Enter to send, Backspace undoes structure, hold Backspace to clear) | `composer/passage-composer.ts`, `composer/hold-timer.ts`, `composer/composer-field/*` | Reassess | It gives the app its own feel, but whether holding keys is the right way to send and clear is worth a fresh look. |
| Hold feedback: draft colour that shifts while a key is held | `composer/draft-store.ts` | Keep | Without visible progress a hold feels like a bug; applies for as long as the composer uses holds. |
| Draft state | `composer/draft-store.ts` | Keep | The composer needs one place for the unsent passage and its segments; rewritten with the new composer. |
| Composer DOM helpers | `composer/composer-dom.ts` | Keep | Caret and focus handling are needed in any contenteditable composer, though the helpers follow the composer's final shape. |
| Segment layout by seam (inline, indented or plain paragraph, after a section) | `composer/segment-visuals.ts` | Keep | This is what turns seams into a book-like page, in both composer and reader. |
| Story view and passage span | `reader/story-view/*`, `reader/passage-span/*` | Keep | Rendering all passages as one continuous text, so you can't tell who wrote what, is the product. |
| "End passage" button in the toolbar | `reader/story-toolbar/*` | Reassess | With a turn order, ending a passage also means handing over the turn, which is new design. |
| Story toolbar (title, actions) | `reader/story-toolbar/*` | Keep | A reader needs a header with the story title and its few actions. |
| Book font picker (four self-hosted fonts, choice kept in localStorage) | `reader/font-picker/*`, `reader/book-fonts.ts` | Keep | Choosing a reading font fits a book-like reader and costs little. |
| Specs for composer, segment visuals and reader | `composer/**/*.spec.ts`, `reader/**/*.spec.ts` | Keep | They describe the expected behaviour and are a checklist for the rebuild, not code to copy. |

## Realtime

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Sending a passage through the hub (`SendPassage` stores and broadcasts) | `StoryApp/StoryApp.Api/Hubs/StoryHub.cs` | Reassess | The Story API is the source of truth; storing could go through the API and broadcasting through the Realtime gateway. |
| One SignalR group per story (`JoinStory`, `LeaveStory`) | `Hubs/StoryHub.cs` | Keep | Changes should only reach the readers of that story, whatever the realtime setup. |
| Editing and deleting passages through the hub | `Hubs/StoryHub.cs` (`EditPassage`, `DeletePassage`) | Drop | A turn is final once written (see Domain). |
| Typing events (`StartTyping`, `StopTyping`) | `Hubs/StoryHub.cs` | Reassess | Follows the typing indicator decision in Domain. |
| Online status broadcast to every connected user | `Hubs/StoryHub.cs` (`UpdateUserStatus`) | Drop | Telling everyone when anyone comes online is chat-app behaviour; whether presence returns is reassessed in Domain. |
| JWT passed as `access_token` query for SignalR | `StoryApp.Api/Program.cs` | Reassess | Depends on the auth choice; with cookies the query parameter is not needed. |
| Hub client with automatic reconnect and connection state | `storyapp-ng/src/app/core/story-hub/story-hub-client.ts`, `provide-story-hub.ts` | Keep | The reader has to show a lost connection and recover from it on its own. |
| Hub event names and payload types | `core/story-hub/hub-events.ts` | Keep | One typed list of events shared by client code; rewritten against the new events. |
| Hub client spec | `core/story-hub/story-hub-client.spec.ts` | Keep | A checklist for the rebuild, not code to copy. |
| System passages | — | Drop | Mentioned in earlier plans, but no longer present in `legacy/`. |

## Plumbing

Frontend paths are relative to `storyapp-ng/src/app/`.

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Runtime `config.json`, read before bootstrap | `core/config/*`, `storyapp-ng/public/config.json` | Keep | One build for every environment fits container deployment. |
| Persisted signal and localStorage wrapper | `core/storage/*` | Keep | A small, tested way to remember choices such as the book font. |
| `Clock` (time signal for relative times) | `core/time/clock.ts` | Keep | Keeps "5 minutes ago" up to date without a timer per component. |
| Logger and global error handler | `core/logging/*` | Keep | One place that writes to the console, silent in production. |
| Notifier and toast outlet | `core/notifications/notifier.ts`, `shared/ui/toast-outlet/*` | Reassess | Errors and confirmations need a place, but their form (toasts) follows from the new design. |
| API error parsing | `core/http/api-errors.ts` | Keep | The frontend needs one way to turn an error response into a message; it follows the backend error format. |
| Form controls (text input, submit button, field label, form error) | `shared/ui/*` | Keep | Shared building blocks for the few forms the app has; restyled in the new look. |
| Format pipes (`time-ago`, `truncate`, `plural`) | `shared/format/*` | Keep | Small, tested helpers for lists and labels. |
| Exception types and exception middleware | `StoryApp/StoryApp.Core/Exceptions/*`, `StoryApp.Api/Middleware/ExceptionHandlingMiddleware.cs` | Reassess | ASP.NET Core has `ProblemDetails` and `IExceptionHandler` built in, which may replace the custom middleware. |
| `ErrorResponse` and `MessageResponse` | `StoryApp.Core/Dtos/Responses/*`, `models/api.ts` | Reassess | Their shape follows the error-handling decision above. |
| `ObjectExtensions.Transform` (a hand-made pipe) | `StoryApp.Core/Extensions/ObjectExtensions.cs` | Reassess | A pipe can read well in chains; options are a C# 14 extension operator (`source \| func`), `?.ToDto()` extension methods, or projecting straight into DTOs on the read side. |

## Styling

Paths are relative to `storyapp-ng/src/`.

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Tailwind 4 with CSS-first config (`@import 'tailwindcss'`, no `tailwind.config.js`) | `styles.css` | Reassess | Tailwind stays, including the squircle utilities, but how it is set up gets a fresh look. |
| Squircle utilities (`squircle-sm` to `squircle-full`) | `styles/squircle.css` | Reassess | Likely kept largely as is: rounded corners that become squircles where the browser supports `corner-shape`, with a radius two steps larger because a squircle looks smaller. |
| Colours taken straight from Tailwind (`stone-*`, `white`), no theme tokens | components, `styles.css` | Reassess | Semantic tokens in `@theme` (surface, ink, accent) would allow a new look or a dark theme without touching every component. |
| System font stack as UI font (`--font-sans`) | `styles.css` (`@theme`) | Reassess | The interface font follows from the new design. |
| Self-hosted book fonts via `@fontsource` | `styles.css`, `package.json` | Keep | Serves the font picker without calling Google Fonts. |
| Base layer (font smoothing, `sa-root` as block) | `styles.css` | Keep | Small global defaults every page needs. |

## Code quality and testing

Frontend paths are relative to `storyapp-ng/`.

| Part | Path | Decision | Explanation |
|---|---|---|---|
| ESLint boundaries (`app → features → shared → core`, features never import each other, `src/testing` only from specs) | `eslint.config.js` | Keep | The linter guards the frontend's boundaries. The backend's module and layer boundaries still need architecture tests of their own. |
| ESLint base config and `simple-import-sort` | `eslint.config.js` | Keep | One import order and the Angular lint rules, so reviews are about content. |
| Prettier (width 100, single quotes, Tailwind class sorting, Angular HTML parser) and `.editorconfig` | `.prettierrc`, `.editorconfig` | Keep | No more discussion about formatting. |
| Vitest with Testing Library and jsdom (`ng test`, coverage in CI) | `package.json`, `tsconfig.spec.json` | Keep | Angular's default runner; Testing Library keeps specs about what the user sees. |
| Shared test fakes, fixtures and helpers | `src/testing/*` | Keep | They keep specs short; rewritten against the new models. |
| Playwright for end-to-end tests | `playwright.config.ts`, `e2e/` | Keep | Kept as the tool; which flows it covers follows from the new app. |
| Backend project settings (`net9.0`, `Nullable` and `ImplicitUsings` per `.csproj`, no shared props, no analyzers, no tests) | `StoryApp/*/*.csproj` | Reassess | The new solution follows ADR-0001; shared `Directory.Build.props`, analyzers and moving to `net10.0` (the current LTS) are their own decision. |

## Packages

Only packages not already covered by a section above.

| Part | Path | Decision | Explanation |
|---|---|---|---|
| Swashbuckle (Swagger UI) next to an unused `Microsoft.AspNetCore.OpenApi` | `StoryApp/StoryApp.Api/StoryApp.Api.csproj`, `Program.cs` | Drop | .NET has OpenAPI built in (`MapOpenApi`); a UI such as Scalar can sit on top, and Swashbuckle is no longer the template default. |
| StackExchange.Redis and Azure.Storage.Blobs | `StoryApp.Infrastructure/StoryApp.Infrastructure.csproj`, `appsettings*.json` | Drop | Referenced but never used; added again when a feature needs them, such as the broker or images. |
| `Microsoft.AspNetCore.SignalR` 1.2.0 and `Microsoft.Extensions.Configuration` | `StoryApp.Api.csproj`, `StoryApp.Services.csproj` | Drop | Both are part of the ASP.NET Core shared framework. |
| EF Core with Npgsql | `StoryApp.Infrastructure.csproj` | Keep | PostgreSQL through EF Core, per [ADR-0002](adr/0002-data-ownership.md); integration tests run against real PostgreSQL. |
| BCrypt and the JWT packages | `StoryApp.Services.csproj`, `StoryApp.Api.csproj`, `StoryApp.Infrastructure.csproj` | Reassess | They follow the auth decision (see Auth). |
| `@angular/cdk` | `storyapp-ng/package.json` | Drop | Installed but never imported. |
| `@angular/aria` | `storyapp-ng/package.json` | Keep | Accessible, unstyled primitives fit a custom Tailwind look. |
| `date-fns` (only used by the time-ago pipe) | `storyapp-ng/package.json`, `src/app/shared/format/time-ago-pipe.ts` | Reassess | `Intl.RelativeTimeFormat` in the browser may do the job without a package. |
| `@microsoft/signalr` | `storyapp-ng/package.json` | Keep | The client for the hub (see Realtime). |

## Tooling and repository

| Part | Path | Decision | Explanation |
|---|---|---|---|
| PostgreSQL in docker-compose | `StoryApp/docker-compose.yml` | Keep | The local database; the image is `postgres:15`, so the version is picked again when it is set up. |
| Redis and pgAdmin in docker-compose | `StoryApp/docker-compose.yml` | Drop | Redis has no function; a database GUI can be a tool on your own machine. |
| CI workflow (format, lint, test and build per app, plus an end-to-end job) | `.github/workflows/ci.yml` | Keep | The shape stays; the steps are rewritten for the new solution. |
| End-to-end job that starts the API, which migrates and seeds on start | `.github/workflows/ci.yml` | Reassess | Follows the seeding decision; integration tests already use Testcontainers. |
| End-to-end spec and its helpers | `storyapp-ng/e2e/*` | Keep | A checklist for the main flows, not code to copy. |
| Dev server proxy for `/api` and `/storyHub` | `storyapp-ng/proxy.conf.mjs` | Keep | Lets the frontend call the API on the same origin during development. |
| Node version pin | `storyapp-ng/.nvmrc` | Keep | Everyone and CI run the same Node version. |
| Editor settings (launch, tasks, settings, extensions) | `.vscode/*`, `storyapp-ng/.vscode/*` | Reassess | They follow the new folder layout and are made again once the solution exists. |
| HTTP scratch file and SignalR test page | `StoryApp.Api/StoryApp.Api.http`, `StoryApp.Api/test-signalr.html` | Drop | Manual test aids for the old endpoints and hub. |
| Secrets in `appsettings*.json` (JWT key, database password) | `StoryApp.Api/appsettings*.json` | Drop | Secrets don't belong in the repository; locally they go in user secrets or environment variables. |
| Composition roots and app shell (`Program.cs`, `app.config.ts`, `app.ts` and its spec, `main.ts`, `index.html`) | `StoryApp.Api/Program.cs`, `storyapp-ng/src/*` | Drop | Their contents are covered by the rows above; the new ones are written for the new structure. |
| Routes with a lazy-loaded story area and a route-scoped store | `storyapp-ng/src/app/app.routes.ts`, `features/story/story.routes.ts` | Keep | Login and register for guests, the story area lazy-loaded, and the story state living as long as its route. |
| Generated project files (`.sln`, `.csproj`, `launchSettings.json`, `angular.json`, tsconfigs, `.postcssrc.json`, `.gitignore`, `.prettierignore`, `package-lock.json`, `favicon.ico`) | `StoryApp/`, `storyapp-ng/` | Drop | They are regenerated by the new setup. |
| Old docs (`AGENTS.md` files, READMEs, `SPEC.md`, `SPECIFICATION.md`, `SETUP.md`) | `legacy/**` | Drop | They describe the old code, not the new one. |
| The `roadmap` skill | `.claude/skills/roadmap/` | Drop | It plans against the old code. |
