# Legacy inventory

What the previous version in `legacy/` (tag `v0-legacy`) contains, and what we do with each part before rebuilding.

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
| Seam (Inline, Paragraph, Section, MajorSection, Chapter) | `Entities/Seam.cs`, `models/story.ts` | Keep | The seam is what makes the result read like a book instead of a chat log. |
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
