# Senior .NET Solution Patterns

A learning repo for the 23 most common senior C# / .NET business-solution patterns. Each pattern gets a small, standalone demo in `demos/NN-name/`, a proof test that shows the problem without the pattern and the fix with it, a one-page pattern note, and rows in a problem-first decision guide. All examples use the same small order-processing domain (OrderFlow), and everything runs locally and in CI.

## Start here

- [`PATTERN-GUIDE.md`](PATTERN-GUIDE.md): start from a symptom, find the pattern that fixes it.
- [`docs/INTERVIEW-CHEATSHEET.md`](docs/INTERVIEW-CHEATSHEET.md): all 20 patterns on one page, for the last ten minutes before an interview.
- [`docs/QUESTION-BANK.md`](docs/QUESTION-BANK.md): every interview question from the pattern notes, each linking to its answer.
- [`docs/ROADMAP.md`](docs/ROADMAP.md): milestones, build order and status.
- [`PLANNING-BRIEF.md`](PLANNING-BRIEF.md): what the project is and why it is built this way.
- [`docs/patterns/00-prerequisites.md`](docs/patterns/00-prerequisites.md): the junior patterns the demos assume.
- [`docs/WORKING-WITH-CLAUDE.md`](docs/WORKING-WITH-CLAUDE.md): how an issue is built with a local Claude Code session.

## Prerequisites

- The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) (`global.json` pins 11.0.100 and rolls forward to later feature bands).
- Docker Desktop with Linux containers, needed from M3 only: some demos start Postgres or RabbitMQ through Testcontainers.

## Run

Everything:

```sh
dotnet test --solution SeniorNetPatterns.slnx
```

One demo (the Microsoft Testing Platform needs `--project`):

```sh
dotnet test --project demos/NN-name/<Name>.Tests
```

For example `dotnet test --project demos/15-optimistic-concurrency/OptimisticConcurrency.Tests`.

## Demos

The status matches [`docs/ROADMAP.md`](docs/ROADMAP.md).

| # | Pattern | Demo folder | Status |
|---|---|---|---|
| #1 | DI & lifetimes | `demos/01-dependency-injection/` | done |
| #2 | Options | `demos/02-options/` | done |
| #3 | Strategy | `demos/03-strategy/` | done |
| #4 | Decorator | `demos/04-decorator/` | done |
| #5 | Adapter | `demos/05-adapter/` | done |
| #6 | CQRS | `demos/06-cqrs/` | done |
| #7 | Mediator + pipeline | `demos/07-mediator-pipeline/` | done |
| #8 | Result | `demos/08-result/` | done |
| #9 | Vertical slices | `demos/09-vertical-slices/` | done |
| #10 | Global error handling | `demos/10-global-error-handling/` | done |
| #11 | Aggregate & value objects | `demos/11-aggregate-value-objects/` | done |
| #12 | Domain events | `demos/12-domain-events/` | done |
| #13 | Repository vs DbContext | `demos/13-repository-vs-dbcontext/` | done |
| #14 | Specification | `demos/14-specification/` | done |
| #15 | Optimistic concurrency | `demos/15-optimistic-concurrency/` | done |
| #16 | Outbox | `demos/16-outbox/` | done |
| #17 | Idempotency | `demos/17-idempotency/` | done |
| #18 | Resilience | `demos/18-resilience/` | done |
| #19 | Pub/Sub | `demos/19-pub-sub/` | done |
| #20 | Cache-aside | `demos/20-cache-aside/` | done |
| #21 | Dead-letter queue | `demos/21-dead-letter-queue/` | not started |
| #22 | State machine | `demos/22-state-machine/` | not started |
| #23 | Background queue | `demos/23-background-queue/` | not started |

The folder names for 06–14 and 16–20 are proposals that each demo's issue confirms.
