# Standalone demos instead of one OrderFlow application

The planning brief originally planned one realistic business application (OrderFlow) with every pattern added to it, plus a few isolated katas. At the kick-off (2026-12-02) we decided that each of the 20 patterns gets its **own standalone demo** (`demos/NN-name/`), which shares no code with other demos and uses the **OrderFlow** nouns only as shared vocabulary. This repository is for learning, with one PR per pattern, about 30 minutes to understand it and at most 15 minutes to plan it. Building on a shared application would make every PR depend on reading earlier ones, and would force a rigid milestone order.

## Considered Options

- **One thin OrderFlow app** (the brief's plan): gives a better interview story and shows patterns combined naturally, but every PR costs extra reading time and the order is rigid.
- **Hybrid**: standalone demos for self-contained patterns and a thin app for the rest. Rejected because it still has the reading-time cost for half the patterns, plus two different structures to learn.

## Consequences

- A demo is one class library plus one xUnit test project. It is a Minimal API project only where the pattern lives at the HTTP edge (#8, #9, #10, #17's Idempotency-Key, and #18).
- Small types (a `Result`, a Testcontainers fixture) are copied between demos on purpose. Do not "fix" this by adding a shared library.
- Combining patterns, such as outbox, pub/sub and idempotent consumer in one flow, is not shown by the 20 demos. An optional combined demo may be planned later as a separate effort.
