# Demo READMEs may explain the pattern

The brief ([section 10.1](../../PLANNING-BRIEF.md#101-inside-a-demo-decided-at-the-kick-off-2026-12-02)) kept a demo's README to "at most ~8 lines", with "No explanation; the note does that". PR #122 gave [demo 01's README](../../demos/01-dependency-injection/README.md) a short memo and diagrams. On 2026-12-31 (#123) the owner chose that as the shape for the demos that follow. We decided that **a demo README has no line limit and may explain its pattern**, in this order:

1. a quick memo: the essence of the pattern and the one rule to remember;
2. what the demo shows: naive against correct;
3. the run command;
4. the three links: pattern note, guide row and proof test;
5. Mermaid diagrams.

This replaces both quoted rules.

## Considered Options

- **Keep the ~8 lines**: nothing is written twice, but someone who opens a demo folder has to go to the note before the code makes sense, and there is no place for a diagram beside the code.
- **Put the memo and the diagrams in the pattern note**: everything stays in one place, but the note is an interview rehearsal text with a soft cap of about 60 lines, and diagrams of the demo's own types belong with the demo.

## Consequences

- The essence of a pattern now appears in two places. To keep the overlap small, the README stays with the demo, while trade-offs and interview questions stay in the note.
- Existing demos may keep their short README. Rewriting them is not part of M6.
- A pattern PR takes a little longer to read, because the README is part of the review.
- `CLAUDE.md` and the brief's sections 10.1 and 12 now give this shape.
