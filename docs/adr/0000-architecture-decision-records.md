# 0000. Architecture decision records

- **Status:** Proposed
- **Date:** 2026-12-03

> **Summary.** In the context of a rebuild in which structural decisions are made quickly and keep being refined as we learn, facing ADRs that are read in parts, by people and by AI agents searching for a term, we decided for living ADRs that always describe the current decision, with a dated history line per change, and Accepted only once a decision has held up in real code, and against an append-only log of ADRs that supersede each other, to make whatever a reader finds in an ADR true, accepting that earlier wording lives in git rather than in the documents.

## Context

Structural decisions are recorded as ADRs in `docs/adr/` (see `AGENTS.md`). There is no official ADR standard: Michael Nygard's original proposal (2011) is a blog post, and [adr.github.io](https://adr.github.io) lists several templates side by side. Our template already combines three of them: Nygard's sections (context, decision, consequences), the considered options of MADR, and a Y-statement as the summary (Olaf Zimmermann).

Two questions were left open. How is a decision changed once it is recorded? And when does an ADR move from Proposed to Accepted? The first answer was Nygard's: an Accepted ADR is never rewritten, and a change is a new ADR that supersedes the old one. Several ADRs were set to Accepted within a day of being written. Shortly after, shared code had to be split per layer, which would have meant a new ADR replacing one section of ADR-0001 while ADR-0001 itself kept its old text.

These ADRs are read in parts: someone searching for a term reads the paragraph around it, and AI agents working in this repository do the same. A note at the top saying that a section is replaced elsewhere is easy to miss, and the old text is then taken as true.

## Considered options

1. **An append-only log** (Nygard). An ADR is never changed; a new ADR supersedes it, and the old one gets the status *Superseded by ADR-NNNN*. The reasoning of every moment stays readable in the documents. But the current state of a subject is spread over several ADRs, and a reader who finds one of them has to check whether it still holds.
2. **Living ADRs.** An ADR always describes the current decision and is edited when that decision changes. The dropped choice moves to the considered options with the reason, and a dated line records the change. What a reader finds is true; the earlier wording is in git.

For the status:

1. **Accepted when decided.** Common in teams, where Accepted means "we agreed and act on it". Working alone, there is no agreement to wait for, so Accepted says little.
2. **Accepted once proven.** Proposed while we work with it and still learn; Accepted once the decision has held up in real code.

## Decision

We take living ADRs, and Accepted once proven.

- **An ADR always describes the current decision.** To change a decision, edit the ADR: the decision and consequences describe what holds now, and the dropped choice moves to the considered options or the context, with the reason it was dropped.
- **Every change to a decision gets a dated line under `## History`** at the end of the ADR: `- 2026-12-03: what changed, and why.` Fixing typos and broken links does not.
- **A new ADR is written for a new subject only.** *Superseded by ADR-NNNN* is used only when a subject is merged into another ADR.
- **Proposed** means in use, still learning. **Accepted** means the decision has held up in real code: at the earliest at the end of the milestone in which it was first used. The Proposed ADRs are reviewed at the end of every milestone.
- **A refinement keeps the status. A change that reverses the core of a decision sets it back to Proposed,** until the new decision has held up in turn.
- **Numbers are assigned in order and never reused.** One decision per ADR, about one page.

## Consequences

**Positive**
- What a reader finds in an ADR is true, also when reading only a part of it.
- The current state of a subject is in one place.
- Accepted has a fixed moment and a meaning: the decision has held up.

**Negative**
- The earlier wording of a decision is in git, not in the documents; the history line and the considered options keep only the gist.
- Editing makes it possible to change a decision without recording why; the history line and the considered options are there to prevent that.
- This differs from the most common ADR practice, so someone used to it has to read this ADR first.

**Follow-up**
- Review the ADRs that are Accepted now against the new meaning of Accepted.
