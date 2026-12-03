# Roadmap

Where the project stands. The reasons behind every decision are in [`PLANNING-BRIEF.md`](../PLANNING-BRIEF.md) (milestones: section 9). Pattern numbers (#1–#20) refer to [`dotnet-senior-patterns.md`](../dotnet-senior-patterns.md). Terms such as *demo*, *proof test*, *naive version* and *pattern note* are defined in [`GLOSSARY.md`](../GLOSSARY.md).

Each milestone is also a [GitHub milestone](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/milestones); every issue is assigned to one.

## How to read this

- **The order is a recommendation, not a dependency chain. Only M0 must come first.** Demos share no code ([ADR 0001](adr/0001-standalone-demos-instead-of-one-app.md)), so any demo can be pulled forward, for example before an interview.
- **Sizing rule:** one PR per pattern, at the smallest size that still shows the concept. Understanding one pattern from its PR takes about 30 minutes; planning one pattern's demo takes at most 15 minutes.
- **Issues for M2–M5 are written at the end of the previous milestone**, one milestone at a time. M0 and M1 issues are written by the kick-off hand-off.
- **Status** is one of: not started / in progress / done. A pattern is done when its four deliverables are merged (brief section 3): working code, proof test, pattern note and guide rows. The status here matches the README's demo table.
- Containers come in only from M3, through Testcontainers ([ADR 0002](adr/0002-testcontainers-only-no-compose-or-aspire.md)).

## @claude Action token

- Token rotation date: TBD (placeholder; filled in by M0's "Install the @claude Action" issue). The subscription token expires after one year.

## M0 Foundation

Built in local Claude Code sessions; the @claude Action is not installed until issue 3.

| Step | Work | Issue | Status |
|---|---|---|---|
| 1 | Build skeleton, CI and README (brief section 10.2) | [#21](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/21) | not started |
| 2 | Prerequisites note `docs/patterns/00-prerequisites.md` (can run in parallel with 1) | [#22](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/22) | not started |
| 3 | Install the @claude Action, `docs/WORKING-WITH-CLAUDE.md`, token rotation date (after 1) | [#23](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/23) | not started |

## M1 Composition & configuration

Infrastructure: none.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #1 | DI & lifetimes | [#24](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/24) | not started |
| #2 | Options | [#25](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/25) | not started |
| #3 | Strategy | [#26](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/26) | not started |
| #4 | Decorator | [#27](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/27) | not started |
| #5 | Adapter | [#28](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/28) | not started |

## M2 Request flow & structure

Infrastructure: none (Minimal API, `WebApplicationFactory`). Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #10 | Global error handling | – | not started |
| #8 | Result | – | not started |
| #7 | Mediator + pipeline | – | not started |
| #9 | Vertical slices | – | not started |

## M3 Domain & data

Infrastructure: none at first, then Postgres via Testcontainers. Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #11 | Aggregate & value objects | – | not started |
| #12 | Domain events | – | not started |
| #14 | Specification | – | not started |
| #13 | Repository vs DbContext | – | not started |
| #6 | CQRS | – | not started |
| #15 | Optimistic concurrency | – | not started |

## M4 Integration & reliability

Infrastructure: in-memory, a fake API, then RabbitMQ and Postgres. Issues written at the end of the previous milestone.

| # | Pattern | Issue | Status |
|---|---|---|---|
| #20 | Cache-aside | – | not started |
| #18 | Resilience | – | not started |
| #19 | Pub/Sub | – | not started |
| #16 | Outbox | – | not started |
| #17 | Idempotency | – | not started |

## M5 Interview pack

No new patterns. Polish `PATTERN-GUIDE.md`, write `docs/INTERVIEW-CHEATSHEET.md` (one page, all 20) and consolidate the question bank. Issues written at the end of the previous milestone.

## Later: Architect track

Separate brief, plan and kick-off (modular monolith, extracting a service, saga, strangler fig, and so on). Not a GitHub milestone yet.
