# StoryApp

People and an AI take turns writing one story, which reads like a single page of a book.

## Language

### People

**User**:
A person who has registered and signs in, with an email address, a password and a pen name.
_Avoid_: Account, profile

**Pen name**:
The name other people see for a user. It does not have to be unique.
_Avoid_: Display name, username

### Stories and turns

**Story**:
One piece of fiction written together by its writers, passage by passage, with an optional title that any writer may set or change.

**Writer**:
A user's or the AI's place in one story. A user who writes in three stories is three writers.
_Avoid_: Author, member, participant

**AI writer**:
The writer in a story whose passages the AI writes. A story has at most one. It has the same freedom as any other writer, seams included.
_Avoid_: Bot, the AI, AiWorker

**Turn**:
One writer's chance to write exactly one passage. Writing the passage ends the turn.

**Turn order**:
The fixed order in which a story's writers take turns, set when the story starts. The first writer begins, and then it goes round.

**Reader**:
Someone reading a story. For now only its writers can read it.

### Text

**Chapter**:
A numbered part of a story, with an optional title that any writer may set or change. It runs from one chapter seam to the next, so it is never empty and a passage lies entirely within one chapter.

**Passage**:
What one writer writes in one turn. Readers are not told which writer wrote which passage, and neither is the AI writer.
_Avoid_: Message, beat, post

**Segment**:
A piece of text inside a passage, ending in a seam.
_Avoid_: Pulse, fragment

**Seam**:
How the text continues across a boundary: after a segment, or between two passages.
_Avoid_: Break, separator

**Inline**:
A seam where the text runs on in the same paragraph.

**Paragraph**:
A seam that starts a new paragraph.

**Section**:
A seam that marks a scene break inside a chapter, shown as white space.
_Avoid_: Scene break, major section

**Chapter seam**:
A seam that starts a new chapter. It only occurs between two passages, and always before the story's first passage. A passage that ends with a chapter seam ends its chapter: the next writer cannot override it.
