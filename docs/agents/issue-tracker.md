# Issue tracker: Linear

Issues and specs for this repo live in Linear: team **Decevy**, project **Story App**. Use the Linear MCP tools (`mcp__claude_ai_Linear__*`) for all operations. Issue ids look like `DEC-123`.

## Conventions

- **Create an issue**: `save_issue` with `team: "Decevy"`, `project: "Story App"`, `title` and `description`. When the issue belongs under a parent that has a milestone, pass the same `milestone`.
- **Read an issue**: `get_issue` for the body, status, labels and relations (`includeRelations: true`); `list_comments` for the discussion.
- **List issues**: `list_issues` with `team: "Decevy"` and `project: "Story App"`, filtered by `state`, `label` or `parentId` as needed.
- **Make an issue a sub-issue of a parent**: `save_issue` with `parentId: "<parent id>"`.
- **Blocking**: Linear's native relation. `save_issue` with `blockedBy: ["<id>", …]` on the blocked issue. An issue is unblocked when every blocker is Done or Canceled.
- **Comment on an issue**: `save_comment` with `issueId` and `body`.
- **Apply / remove labels**: `save_issue` with `addLabels` / `removeLabels`. Never pass `labels`: it replaces the whole set.
- **Status**: set **In Progress** and assignee `me` when work starts, **In Review** once the work is built and waits for the owner's review (committed or not, with or without a PR), **Done** once it is merged to `main`. A rejected issue goes to **Canceled**.
- **Close**: comment the outcome, then set the status to Done (or Canceled).

Team Decevy is shared with other projects: always scope queries to project Story App.

## No tracker references in the repo

No issue ids, Linear URLs or the word "Linear" in branch names, commit messages, PR titles or bodies, or code. Link a branch or PR from the issue side instead: `save_issue` with `links: [{url, title}]`.

## When a skill says "publish to the issue tracker"

Create a Linear issue as in **Create an issue** above.

## When a skill says "fetch the relevant ticket"

Read it as in **Read an issue** above.

## Wayfinding operations

Used by `/wayfinder`. The **map** is a single issue with **child** issues as tickets.

- **Map**: a single issue labelled `wayfinder:map`, holding the Notes / Decisions-so-far / Fog body. Create the `wayfinder:*` labels in team Decevy (`save_issue_label`) the first time they're needed.
- **Child ticket**: a sub-issue of the map (see **Make an issue a sub-issue of a parent**), labelled `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). Once claimed, the ticket is assigned to the driving dev.
- **Blocking**: Linear's native relation, as in **Blocking** above.
- **Frontier query**: `list_issues` with `parentId: "<map id>"`, keep the ones not Done or Canceled, drop any with an unfinished blocker (`get_issue` with `includeRelations: true`) or an assignee; first in map order wins.
- **Claim**: `save_issue` with `assignee: "me"`, the session's first write.
- **Resolve**: `save_comment` with the answer, set the ticket to Done, then append a context pointer (gist + link) to the map's Decisions-so-far.
