# Three more patterns after the first 20

The brief ([section 2](../../PLANNING-BRIEF.md#2-scope)) fixed the scope at 20 senior patterns. With all 20 built, the demos themselves showed three gaps: demo 19's consumer has no answer to a message that always fails, no demo runs any background work, and no demo controls which order status may follow which (demo 09 cancels an order whatever its status). On 2026-12-31 (#123) we decided to **add three patterns as milestone M6**, under the same rules as the first 20:

- pattern 21, **Dead-letter queue**: a message that keeps failing is set aside after a retry limit, so the next one gets through;
- pattern 22, **State machine**: one table lists every allowed move of an order's status, and any other move is refused;
- pattern 23, **Background queue**: a hosted worker sends the waiting emails, and at shutdown the app waits for them, up to the host's shutdown timeout.

They are built in the order 22, 23, 21, from no infrastructure to RabbitMQ.

## Considered Options

- **Stop at 20 and go to the architect track**: the list stays as planned, but the three gaps stay open, and all three are senior topics, not architect ones.
- **Extend demos 09, 16 and 19**: no new folders, but each of those demos would then teach two patterns, and each pattern gets its own demo ([ADR 0001](0001-standalone-demos-instead-of-one-app.md)).
- **Also add keyset pagination and tenant isolation**: both are useful, but they are asked about less often in interviews, and the milestone would be longer.

## Consequences

- The new numbers go at the end, so no existing folder, note or link changes. In [`dotnet-senior-patterns.md`](../../dotnet-senior-patterns.md) each new pattern sits in the table of its category, so the numbers there no longer run in one sequence.
- The list is closed again at 23. Another pattern needs its own ADR.
- The brief, the pattern list, the roadmap, the README and the glossary now say 23. Text about earlier milestones, such as "all 20" for M5, stays as it was.
- The cheat sheet and the question bank cover the first 20 until M6's closing ticket adds the new patterns.
