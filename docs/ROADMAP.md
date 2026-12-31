# Roadmap

Where the project stands. The reasons behind every decision are in [`PLANNING-BRIEF.md`](../PLANNING-BRIEF.md) (milestones: section 9). Pattern numbers (#1–#23) refer to [`dotnet-senior-patterns.md`](../dotnet-senior-patterns.md). Terms such as *demo*, *proof test*, *naive version* and *pattern note* are defined in [`GLOSSARY.md`](../GLOSSARY.md).

Each milestone is also a [GitHub milestone](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/milestones); every issue is assigned to one.

## How to read this

- **Order and sizing:** only M0 must come first; the rest is a recommended order, one small PR per pattern. See [brief section 9](../PLANNING-BRIEF.md#9-milestones).
- **Issues for M2–M5 are written at the end of the previous milestone**, one milestone at a time. M0 and M1 issues are written by the kick-off hand-off.
- **Status** is one of: not started / in progress / done. A pattern is done when its four deliverables are merged (brief section 3): working code, proof test, pattern note and guide rows. The status here matches the README's demo table.
- Containers come in only from M3, through Testcontainers ([ADR 0002](adr/0002-testcontainers-only-no-compose-or-aspire.md)).

## M0 Foundation

Built in local Claude Code sessions, like every issue after it ([ADR 0004](adr/0004-local-sessions-instead-of-the-claude-action.md)).

| Step | Work | Issue | Status |
|---|---|---|---|
| 1 | Build skeleton, CI and README (brief section 10.2) | [#21](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/21) | done |
| 2 | Prerequisites note `docs/patterns/00-prerequisites.md` (can run in parallel with 1) | [#22](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/22) | done |
| 3 | Switch to local `/implement` sessions: ADR 0004, `docs/WORKING-WITH-CLAUDE.md` (after 1) | [#23](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/23) | done |

## M1 Composition & configuration

Infrastructure: none.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #1 | DI & lifetimes | [#24](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/24) | done |
| #2 | Options | [#25](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/25) | done |
| #3 | Strategy | [#26](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/26) | done |
| #4 | Decorator | [#27](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/27) | done |
| #5 | Adapter | [#28](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/28) | done |

## M2 Request flow & structure

Infrastructure: none (Minimal API, `WebApplicationFactory`). Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #10 | Global error handling | [#50](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/50) | done |
| #8 | Result | [#51](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/51) | done |
| #7 | Mediator + pipeline | [#52](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/52) | done |
| #9 | Vertical slices | [#53](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/53) | done |

## M3 Domain & data

Infrastructure: none at first, then Postgres via Testcontainers. Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #11 | Aggregate & value objects | [#70](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/70) | done |
| #12 | Domain events | [#71](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/71) | done |
| #14 | Specification | [#72](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/72) | done |
| #13 | Repository vs DbContext | [#73](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/73) | done |
| #6 | CQRS | [#74](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/74) | done |
| #15 | Optimistic concurrency | [#75](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/75) | done |

## M4 Integration & reliability

Infrastructure: in-memory, a fake API, then RabbitMQ and Postgres. Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #20 | Cache-aside | [#96](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/96) | done |
| #18 | Resilience | [#97](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/97) | done |
| #19 | Pub/Sub | [#98](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/98) | done |
| #16 | Outbox | [#99](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/99) | done |
| #17 | Idempotency | [#100](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/100) | done |

## M5 Interview pack

No new patterns. Polish `PATTERN-GUIDE.md`, write `docs/INTERVIEW-CHEATSHEET.md` (one page, all 20) and consolidate the question bank. Issues written at the end of the previous milestone.

| Work | Issue | Status |
|---|---|---|
| Guide polish: [`PATTERN-GUIDE.md`](../PATTERN-GUIDE.md) | [#112](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/112) | done |
| Cheat sheet: [`docs/INTERVIEW-CHEATSHEET.md`](INTERVIEW-CHEATSHEET.md) | [#113](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/113) | done |
| Question bank: [`docs/QUESTION-BANK.md`](QUESTION-BANK.md) | [#114](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/114) | done |

## M6 More senior patterns

Infrastructure: none at first, then RabbitMQ via Testcontainers. Three patterns added after the first 20 ([ADR 0008](adr/0008-three-more-patterns-after-the-first-20.md)). Issues written after M5 was done.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #22 | State machine | [#125](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/125) | not started |
| #23 | Background queue | [#126](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/126) | not started |
| #21 | Dead-letter queue | [#127](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/127) | not started |

## Later: Architect track

Separate brief, plan and kick-off (modular monolith, extracting a service, saga, strangler fig, and so on). Not a GitHub milestone yet.
