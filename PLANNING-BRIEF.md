# Planning Brief: .NET Senior Patterns Learning Repository

*Written 2026-12-02 · Status: agreed direction, ready for the kick-off planning session*

This brief records the decisions made before any code was written. Any person or Claude session working in this repo should read this file first. If something here conflicts with a later document (roadmap, CLAUDE.md, an issue), the later document wins, but it should say so and update this brief.

Companion file: [`dotnet-senior-patterns.md`](dotnet-senior-patterns.md) is the list of the 23 senior patterns, plus the junior and architect lists, with descriptions and learning links. Pattern numbers (#1–#23) in this brief refer to that file.

---

## 1. Purpose

This is a **personal learning project**. It has two goals:

1. **Interview readiness.** In a senior .NET interview, I can explain each pattern: what it is, which problem it solves, how it looks in .NET, its trade-offs and when *not* to use it. I can back this up with something I have actually built.
2. **A reminder for real work.** When I meet a problem in a real project, I can open one document in the repo root, find my symptom and see which pattern fits, with links to my own working example.

Success means I can answer the interview questions in each pattern's notes without looking, and the root guide sends me to the right pattern for a real problem within a minute.

## 2. Scope

**In scope**
- The 23 senior patterns, each in its own small, standalone **demo** (`demos/NN-name/`) that uses the shared OrderFlow vocabulary. See [ADR 0001](docs/adr/0001-standalone-demos-instead-of-one-app.md).
  *Note (2026-12-31): the scope was 20 patterns until M5; #21, #22 and #23 were added as M6, and the list is closed again at 23 ([ADR 0008](docs/adr/0008-three-more-patterns-after-the-first-20.md)).*
- Interview notes for every pattern.
- A problem-first decision guide in the repo root.
- Automated tests that *prove* each pattern's value.

**Later (separate planning)**
- The architect track: modular monolith, extracting a service, saga, strangler fig, and so on.
- An optional **combined demo** showing several patterns working together (for example outbox, pub/sub and idempotent consumer in one flow), after all 23 demos exist.

**Out of scope**
- Any front end. The API is exercised with `.http` files and an OpenAPI UI (Scalar).
- Azure or any other cloud service. Everything runs locally and in GitHub Actions CI.
- Production concerns that teach no pattern: authentication, deployment pipelines beyond CI, UI polish.

## 3. What "done" means for each pattern

A pattern is done when all four of these exist and are merged:

| Deliverable | What it contains |
|---|---|
| **Working code** | A standalone demo in `demos/NN-name/`: the smallest code that shows the pattern, using OrderFlow nouns. |
| **Proof test** | A test that shows the problem *without* the pattern and the fix *with* it, or at minimum a test that fails if the pattern is removed. Examples are in section 8. |
| **Interview notes** | `docs/patterns/NN-name.md`, using the template in section 5. |
| **Guide entry** | One or more symptom rows in the root `PATTERN-GUIDE.md` that point to the notes and the code. |

## 4. The root decision guide (`PATTERN-GUIDE.md`)

- It lives in the **repository root** and is linked at the top of the README.
- It is **organised by problem or symptom, not by pattern name**. Example rows:

| I notice that… | Consider | Main trade-off | Links |
|---|---|---|---|
| Two users overwrote each other's changes | Optimistic concurrency (#15) | Callers must handle 409 and retry | note · demo · proof |
| We saved the order but the event was never published | Transactional outbox (#16) | Extra table, background publisher, at-least-once delivery | note · demo · proof |
| The same message was processed twice | Idempotent consumer (#17) | Must store processed message IDs | note · demo · proof |
| An `if`/`switch` on customer type keeps growing | Strategy (#3) | More types to navigate | note · demo · proof |
| A flaky external API takes our service down | Retry + circuit breaker + timeout (#18) | Retries can duplicate non-idempotent calls | note · demo · proof |

- Symptoms are grouped into sections such as *Configuration & wiring*, *Request flow & errors*, *Business rules & data*, *Integration & reliability* and *Performance*.
- One pattern may appear under several symptoms, and one symptom may list alternatives.
- The **Links** column holds `note · demo · proof`: the pattern note, the demo folder, and the proof test file itself.
- The guide also includes a short **"When NOT to"** table with three columns, *Temptation · Why it hurts · Do this instead*, covering common over-engineering traps: generic repositories, CQRS everywhere, microservices too early, a mediator in a tiny app.
- Agreed shape: [prototype guide](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/blob/prototype/pattern-note/PATTERN-GUIDE.md) (throwaway branch, never merged).
- The guide is built **incrementally**. Every pattern PR adds its own rows. M5 (Interview pack) polishes it.
- One line under the guide's title points beginners to the seven junior patterns in the **prerequisites note**. The guide has no junior rows.

## 5. Interview notes template (`docs/patterns/NN-name.md`)

Under the title, each note has one header line: **Category · Demo link · Guide link**. Then these sections, in this order:

1. **In one sentence.** The elevator answer.
2. **The problem.** A concrete business scenario, ideally taken from OrderFlow.
3. **How it looks in .NET.** The key types and APIs, where the code lives in this repo, and **one snippet of 15 lines at most** showing the core of the pattern.
4. **Trade-offs.** What it costs: complexity, performance, operations.
5. **When NOT to use it.**
6. **Junior vs senior vs architect view.** One line each, showing how the understanding deepens.
7. **Interview questions.** Three to five likely questions, each with a short model answer.
8. **Proof in this repo.** The test name and what it demonstrates.
9. **Learn more.** Links copied from `dotnet-senior-patterns.md`, plus any found during the work.

Notes are short: about 1.5 screens, with a soft cap of **about 60 lines** (about 10 minutes to read). They are for rehearsal, not textbooks. Agreed example: [prototype note for #15](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/blob/prototype/pattern-note/docs/patterns/15-optimistic-concurrency.md) (throwaway branch, never merged).

**Prerequisites note** (decided at the kick-off, 2026-12-02). The seven junior patterns in `dotnet-senior-patterns.md` (Layered, MVC, Factory Method, Builder, Singleton, Observer, Template Method) share one file, `docs/patterns/00-prerequisites.md`, with about 15 lines each and no demos or proof tests. Each senior note's **Junior** line (section 6) names the junior pattern it grows out of and links to its section: Singleton → #1, Factory Method and Template Method → #3, Observer → #12, Layered and MVC → #9. Builder is linked from no note; it appears only as test-data builders in proof tests.

## 6. Technical decisions

| Area | Decision | Reason |
|---|---|---|
| Runtime | **.NET 11**, pinned with `global.json` | Decided at the kick-off (2026-12-02), replacing .NET 10 LTS: the newest release, already installed. The notes point out where .NET 10 LTS differs. |
| API style | ASP.NET Core **Minimal APIs**, feature folders (vertical slices) | Matches pattern #9 and keeps endpoints next to their handlers. |
| Database | **PostgreSQL** in Docker | Light, cross-platform, works with Testcontainers. Optimistic concurrency uses Postgres' `xmin` system column or an explicit version column; the notes explain SQL Server's `rowversion` as well. |
| Data access | **EF Core**, plus a lean read path (`AsNoTracking` projections, optionally Dapper) | Needed for #6, #13 and #14. |
| Messaging | **RabbitMQ** in Docker with the official client, **hand-rolled outbox and consumer** | Hand-rolling teaches #16, #17 and #19 directly. MassTransit v9 is commercial; it is mentioned in the notes only. |
| Mediator | **Hand-rolled** dispatcher with pipeline steps | Teaches #7 without the MediatR licence question. MediatR appears in the notes only. |
| Result type | Small in-repo `Result`/`Error` type | Teaches #8. Libraries such as ErrorOr or FluentResults are mentioned in the notes. |
| Validation | FluentValidation, run in the dispatcher pipeline | Common in .NET business apps. |
| Resilience | `Microsoft.Extensions.Http.Resilience` (Polly v8) | The current Microsoft-recommended package; `Microsoft.Extensions.Http.Polly` is deprecated. |
| Caching | `HybridCache`, in-memory only (no Redis) | Keeps the setup local and simple while still teaching #20. Redis can be added later. |
| Local run | **Testcontainers only**: no Docker Compose, no Aspire | Decided at the kick-off (2026-12-02, [ADR 0002](docs/adr/0002-testcontainers-only-no-compose-or-aspire.md)). Demos run through their proof tests, and each container demo starts its own Postgres or RabbitMQ. Prerequisite: Docker Desktop with Linux containers. Aspire belongs to the architect track. |
| Tests | **xUnit**, **Testcontainers**, ASP.NET Core `WebApplicationFactory` | Real infrastructure in integration tests, both locally and in CI. |
| Fake external services | A small fake Payment API inside the solution, with switchable fault injection (delays, 500s, timeouts) | Needed to prove #18. #5 uses two in-process fakes instead (section 8). |
| Language of docs | English | |

**Reviewable as of M0.** Any of these can change at the kick-off. If one does, update this table.

*Note (2026-12-04): #12 uses SQLite in-memory to show `SaveChanges` without a container. Postgres stays the only container database, and [ADR 0002](docs/adr/0002-testcontainers-only-no-compose-or-aspire.md) still holds.*

## 7. The shared vocabulary: OrderFlow

OrderFlow is a made-up order-management business. It is **not an application**: each demo borrows its nouns and scenario from it, so the demos read as one story without sharing code (see [ADR 0001](docs/adr/0001-standalone-demos-instead-of-one-app.md) and [`GLOSSARY.md`](GLOSSARY.md)). The areas below show which demo takes its scenario from where.

- **Catalogue:** products and prices. Read-heavy, which gives a home to caching (#20), the read side of CQRS (#6) and Specification (#14).
- **Ordering:** place, confirm and cancel orders. This is the core aggregate with invariants (#11), domain events (#12), the main vertical slices (#9) and the order's lifecycle (#22).
- **Inventory:** stock levels reserved by orders. Concurrent updates give a home to optimistic concurrency (#15).
- **Pricing & shipping rules:** rules that vary by customer type, country or weight. A home for Strategy (#3).
- **Payments:** calls the fake external Payment API through an adapter (#5), with resilience (#18) and idempotency keys (#17).
- **Notifications:** consumes `OrderPlaced` integration events from RabbitMQ (#19), published through the outbox (#16) and handled idempotently (#17). A message that always fails goes to a dead-letter queue (#21), and a background queue sends the confirmation emails (#23).

Each demo models only the slice of OrderFlow its pattern needs.

## 8. Proof scenarios (one per pattern)

| # | Pattern | Proof idea |
|---|---|---|
| 1 | DI & lifetimes | A demo reproduces a captive dependency (a scoped service inside a singleton). Container scope validation catches it, and the fixed version passes. |
| 2 | Options | A missing or invalid setting stops the app at startup through `ValidateOnStart`, instead of failing on the first request. |
| 3 | Strategy | A new customer type is added by registering one class, with no change to existing code. Tests cover each strategy. |
| 4 | Decorator | A caching or logging decorator is added around a service. Tests show the inner service is called once for repeated requests. |
| 5 | Adapter | Business code calls `IPaymentGateway`. Two in-process fake providers (`AcmePay`, `ZetaPay`) each sit behind their own adapter. Swapping them is a one-line DI change with no change to business code. The naive version calls `AcmePay`'s types directly. |
| 6 | CQRS | Both halves in one demo, against Postgres. The command `ChangeProductPrice` goes through a tracked entity and `SaveChanges`. The query `GetCatalogue` is an `AsNoTracking` projection into a DTO: one `SELECT` of only the projected columns, with nothing in the change tracker. The naive version reads through the tracked entity and maps it afterwards. |
| 7 | Mediator + pipeline | One validation step and one logging step apply to every handler, proven by tests with no per-handler code. |
| 8 | Result | An expected business failure returns a typed error mapped to `ProblemDetails` with the correct status code, without an exception being thrown. |
| 9 | Vertical slices | An architecture test (for example NetArchTest) checks that feature folders don't reference each other's internals. |
| 10 | Global error handling | An unhandled exception anywhere returns a consistent `ProblemDetails` response with a correlation ID. |
| 11 | Aggregate & value objects | Invalid state, such as a negative quantity or modifying a confirmed order, cannot be created. Domain unit tests need no database. |
| 12 | Domain events | Placing an order raises `OrderPlaced`, and its handler runs as part of the same unit of work. |
| 13 | Repository vs DbContext | The same feature is implemented both ways, with a short comparison in the notes. |
| 14 | Specification | One specification is reused by two queries and tested in isolation. |
| 15 | Optimistic concurrency | Two parallel stock reservations for the last item: without the version check both succeed (overselling); with it, one gets a conflict. |
| 16 | Outbox | A simulated crash after saving but before publishing: the naive version loses the event, the outbox version delivers it after restart. |
| 17 | Idempotency | **Both scenarios, as two proof pairs in one demo** (a Minimal API plus Postgres). (1) `OrderPlacedHandler` is called twice with the same message ID: the naive consumer creates two notifications, and the idempotent one stores processed IDs and creates one. No RabbitMQ is needed; the duplicate delivery is simulated. (2) `POST /payments` is sent twice with the same `Idempotency-Key`: the payment is charged once. This demo is a deliberate exception to the 30-minute budget and to the single proof pair. |
| 18 | Resilience | Fault injection makes the payment API fail transiently. Without resilience the order fails; with it, the order succeeds. Under sustained failure the circuit opens and the app fails fast. |
| 19 | Pub/Sub | The notification consumer reacts to `OrderPlaced` without Ordering knowing it exists. Adding a second subscriber needs no change in Ordering. |
| 20 | Cache-aside | Repeated catalogue reads hit the database once. Updating a product invalidates the cached entry. |
| 21 | Dead-letter queue | A message that always fails waits in front of a good one. The naive consumer puts it back every time, so it is retried without end. With a retry limit and a dead-letter queue, the bad message is set aside and the good one gets through. |
| 22 | State machine | A shipped order is cancelled. The naive order allows it, because its cancel method forgets to check the status. With one table of allowed moves, the cancel is refused and the order stays shipped. |
| 23 | Background queue | The app stops while confirmation emails are still waiting. The naive version starts each email with `Task.Run` and loses them; with a hosted worker and a bounded queue, the host waits for them, up to its shutdown timeout. |

The "without the pattern" half of a proof uses a **naive version**: the same feature written the obvious way, *without* the pattern, so the test can show the problem the pattern solves. For example, `NaiveReserveStock` reads the stock, subtracts one and saves with no version check, so two parallel orders oversell. The naive version is deliberately not wrong-looking; it is what most people would write first. It lives only in the demo's test project (see section 10.1), never in the demo's main code. The term is defined in [`GLOSSARY.md`](GLOSSARY.md).

## 9. Milestones

| Milestone | Content (recommended build order) | Infrastructure | Planning needed |
|---|---|---|---|
| **M0 Foundation** | Three issues, built in local Claude Code sessions: (1) **build skeleton, CI and README** (`global.json`, `Directory.Build.props`, `Directory.Packages.props`, empty `SeniorNetPatterns.slnx`, `ci.yml`, README); (2) **prerequisites note** (`docs/patterns/00-prerequisites.md`, can run in parallel); (3) ~~**install the @claude Action**, after (1), plus `docs/WORKING-WITH-CLAUDE.md` and the token rotation date~~ **switch to local `/implement` sessions** and rewrite `docs/WORKING-WITH-CLAUDE.md` for that loop ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)). See section 10.2. `CLAUDE.md`, `docs/ROADMAP.md`, the notes template and the empty `PATTERN-GUIDE.md` are written by the kick-off hand-off session, not M0 | – | **Kick-off session** (this brief is its input) |
| **M1 Composition & configuration** | #1 DI & lifetimes → #2 Options → #3 Strategy → #4 Decorator → #5 Adapter | None | Kick-off writes the issues |
| **M2 Request flow & structure** | #10 Global error handling → #8 Result → #7 Mediator + pipeline → #9 Vertical slices | None (Minimal API, `WebApplicationFactory`) | Each demo planned when its issue is written (≤ 15 min) |
| **M3 Domain & data** | #11 Aggregate & value objects → #12 Domain events → #14 Specification → #13 Repository vs DbContext → #6 CQRS → #15 Optimistic concurrency | None at first, then Postgres via Testcontainers | Same |
| **M4 Integration & reliability** | #20 Cache-aside → #18 Resilience → #19 Pub/Sub → #16 Outbox → #17 Idempotency | In-memory, fake API, then RabbitMQ and Postgres | Same |
| **M5 Interview pack** | Polish `PATTERN-GUIDE.md`, write `docs/INTERVIEW-CHEATSHEET.md` (one page, all 20), consolidate the question bank | – | No |
| **M6 More senior patterns** | Three patterns added after the first 20 ([ADR 0008](docs/adr/0008-three-more-patterns-after-the-first-20.md)): #22 State machine → #23 Background queue → #21 Dead-letter queue | None at first, then RabbitMQ via Testcontainers | Same as M2 to M4 |
| **Later: Architect track** | Separate brief and plan | – | Own kick-off |

Milestones follow the four categories of [`dotnet-senior-patterns.md`](dotnet-senior-patterns.md), ordered so infrastructure grows gradually: the first eleven demos need no containers. Within a milestone, each demo builds on the *idea* of the one before (for example #19 Pub/Sub → #16 Outbox → #17 Idempotency).
*Note (2026-12-31): M6 is the exception. It fills gaps in two of the categories, so its three demos don't build on each other ([ADR 0008](docs/adr/0008-three-more-patterns-after-the-first-20.md)).*

**The order is a recommendation, not a dependency chain** (decided at the kick-off, 2026-12-02). Only M0 must come first. Demos share no code, so any demo can be pulled forward, for example before an interview. Issues are still written one milestone at a time. Demo folders keep their **pattern number** (`demos/15-optimistic-concurrency/`), not their build position, so they match `docs/patterns/15-…` and the guide.

**Sizing rule (decided at the kick-off, 2026-12-02).** This is a demo app for learning, so the plan stays small:
- **One PR per pattern**, built at the smallest size that still shows the concept.
- Understanding one pattern from its PR should take about **30 minutes**.
- Planning one pattern's demo should take **no more than 15 minutes**.
- Infrastructure work (M0) is kept to as few PRs as possible.

## 10. Proposed repository layout

```
/README.md                   What this is, how to run it, links to the guide
/SeniorNetPatterns.slnx      The one solution; each demo adds its projects under a /demos/NN-name/ solution folder
/global.json                 .NET SDK pin and the Microsoft Testing Platform runner
/Directory.Build.props       Shared build settings (net11.0, nullable, warnings as errors)
/Directory.Packages.props    Central Package Management: every package version in one place
/docs/WORKING-WITH-CLAUDE.md How an issue is built with a local Claude Code session
/PATTERN-GUIDE.md            Problem-first decision guide (root, easy to find)
/PLANNING-BRIEF.md           This document
/dotnet-senior-patterns.md   Pattern list with learning links
/CLAUDE.md                   Conventions for Claude sessions
/docs/ROADMAP.md             Milestones, status, links to issues
/docs/patterns/              One interview note per pattern (01-…md to 23-…md), plus 00-prerequisites.md for the junior patterns and _TEMPLATE.md
/GLOSSARY.md                 Project terms: demo, proof test, pattern note, OrderFlow
/docs/adr/                   Architecture decision records (ADRs), including decisions that change this brief
/demos/NN-name/              One standalone demo per pattern: a class library (or Minimal API) plus its xUnit test project
/.github/workflows/          CI and the Claude Code action
```

Demos share no code; small types are copied on purpose.

### 10.1 Inside a demo (decided at the kick-off, 2026-12-02)

```
demos/15-optimistic-concurrency/
  README.md                         Quick memo, what it shows, how to run it, links, diagrams
  OptimisticConcurrency/            Class library, or a Minimal API for HTTP-edge patterns
  OptimisticConcurrency.Tests/      xUnit v3
    ProofTests.cs                   The proof
    Naive/NaiveReserveStock.cs      The naive version (only here, never in the main project)
```

- **Project names** are the pattern name in PascalCase, with no `src/` or `tests/` levels. The namespaces match the project names.
- **Proof tests:** one `ProofTests` class with a pair of tests that read as the proof, and both pass:
  - `Without_<pattern>_<bad outcome>` runs the naive version and asserts the problem happens, for example `Without_version_check_two_parallel_reservations_oversell`.
  - `With_<pattern>_<good outcome>` runs the demo's code and asserts the fix, for example `With_version_check_second_reservation_gets_conflict`.
  - Where a naive version makes no sense, there is a single test that would fail if the pattern were removed.
    *Note (2026-12-03): the example here was the #9 architecture test; #9 now gets a proof pair, so its rule is seen failing on naive types ([ADR 0005](docs/adr/0005-vertical-slices-gets-a-proof-pair.md)).*
- **Naive version:** in the test project's `Naive/` folder, with type names starting with `Naive`.
- **Other tests:** only the proof tests, plus a few extra tests where the pattern has variants (for example one per strategy in #3).
- **`// PATTERN:` comments** mark the one to three lines where the pattern actually happens, and say *why*. Searching the repo for `PATTERN:` lists them all.
- **README:** no line limit. In this order: a quick memo (the essence of the pattern and the one rule to remember), what the demo shows (naive against correct), the run command (`dotnet test --project demos/15-optimistic-concurrency/OptimisticConcurrency.Tests`; the Testing Platform needs `--project`), links to the pattern note, the guide row and the proof test, then Mermaid diagrams, and a further section only for a question the reader is likely to ask next. The pattern's trade-offs and interview questions stay in the note.
  *Note (2026-12-31): the README was a few lines with no explanation; now it may explain the pattern, as [demo 01's](demos/01-dependency-injection/README.md) does. Existing demos may keep their short README ([ADR 0009](docs/adr/0009-demo-readmes-may-explain-the-pattern.md)).*

### 10.2 Build and CI (decided at the kick-off, 2026-12-02)

- `global.json` pins SDK `11.0.100` with `rollForward: latestFeature` and sets `"test": { "runner": "Microsoft.Testing.Platform" }` for xunit.v3.
- `Directory.Build.props`: `net11.0`, nullable, implicit usings, `TreatWarningsAsErrors`.
- `Directory.Packages.props` (Central Package Management) starts with `xunit.v3` 4.x only. Every other package is added by the first demo that needs it.
- Each demo PR adds its two projects to `SeniorNetPatterns.slnx` with `dotnet sln add --solution-folder`.
- `.github/workflows/ci.yml` runs on pull requests and pushes to `main`, on `ubuntu-24.04`. It uses `actions/setup-dotnet` with `global-json-file`, runs `dotnet build -c Release`, then `dotnet test --solution SeniorNetPatterns.slnx -c Release --no-build`. The test step is skipped while no `*.Tests.csproj` exists, because `dotnet test` crashes on a solution with no test projects. No coverage and no caching. ~~The owner makes CI a required check on `main`.~~ CI is advisory: the owner checks it is green before merging.
  *Note (2026-12-03): GitHub Free has no branch protection on private repos, so CI is not a required check ([ADR 0003](docs/adr/0003-ci-is-advisory-no-required-check.md)).*
- ~~The Action's install PR from `/install-github-app` is edited **before it is merged** to add the section 11 guards, so they are live from the first run. Acceptance includes: an `@claude` comment on a `wayfinder:` issue starts no run.~~
  *Note (2026-12-03): the Action is not installed; issues are built in local sessions ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)).*
- The README has one paragraph on what the repo is, links (guide first, then the roadmap, this brief, the prerequisites note and `docs/WORKING-WITH-CLAUDE.md`), the prerequisites, how to run everything and one demo, and a 23-row demo table with a status column.

## 11. Way of working

### Planning sessions
1. **Kick-off**, in Claude Code, using this brief. Output: `docs/ROADMAP.md`, `CLAUDE.md`, the notes template and the guide skeleton, committed straight to `main`, and GitHub issues for M0 and M1.
*Note (2026-12-03): the kick-off output went through the integration branch `kickoff-handoff` and PR #20 instead of being committed straight to `main`, so it arrived together for one review.*
*Note (2026-12-02): with standalone demos ([ADR 0001](docs/adr/0001-standalone-demos-instead-of-one-app.md)) and the 15-minute planning cap, the two deep dives below are replaced by planning each demo when its issue is written.*

2. ~~**Domain deep dive.**~~ *(superseded)* Model the order, inventory and payment concepts, invariants and events before writing M3 issues.
3. ~~**Reliability deep dive.**~~ *(superseded)* Decide the outbox publishing approach, message format, consumer deduplication storage, and exactly how crashes and duplicates are simulated.
4. Other milestones get their issues written at the end of the previous milestone, without a separate session.

### Issues
Every Claude session starts with no memory, so each issue must be **self-contained**:
- Goal, and which pattern numbers it covers.
- Scope: what is in and what is explicitly out.
- Acceptance criteria, including the proof test that must pass.
- Which docs to update: the pattern notes and the guide rows.
- Links to this brief, the roadmap and any relevant ADR in `docs/adr/`.

**How the Action is set up (decided at the kick-off, 2026-12-02).**
*Note (2026-12-15): agents run in GitHub Actions again, as a label-started agent factory ported from ePostIt, not as the `@claude` mention Action described here ([ADR 0007](docs/adr/0007-agent-factory-in-github-actions.md)).*
*Note (2026-12-03): superseded, the Action is not installed. Each issue is built in a local Claude Code session with `/implement` on its own branch, and the owner merges ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)). Kept below for the record, and as the guard list if the Action is ever installed.*
- It authenticates with a **subscription token** (`CLAUDE_CODE_OAUTH_TOKEN` from `claude setup-token`), not an API key. The ceiling is **$0 on top of the Claude plan**: paid usage credits stay off, so a run that hits a limit stops. GitHub Actions minutes stay inside the free allowance.
- Only the **`@claude` mention workflow** is installed. There is no automatic PR review, because my own review is the learning step.
- A run starts only from an **`@claude` comment by the owner** on an issue or PR. The workflow has no `issues:` events, checks `author_association == 'OWNER'`, and skips any issue with a `wayfinder:` label.
- Per-run limits: `timeout-minutes: 30`, `--max-turns 40`, `--model claude-sonnet-5-5`, and one run at a time (`concurrency`).
- The token expires after one year. `docs/ROADMAP.md` carries the rotation date.

### Pull requests
- One issue per PR. Keep PRs small enough to review in one sitting.
- CI (build plus all tests, including Testcontainers integration tests) must pass.
- The PR description explains **the decisions and trade-offs made**, not just what changed. This is learning material.
- The PR updates the pattern notes and the `PATTERN-GUIDE.md` rows for its pattern.

### My review is the learning step
Merging without understanding defeats the purpose. Before merging each PR:
- I read the code and the notes.
- I ask questions as review comments, and Claude answers or adjusts.
- I can explain the pattern in my own words using the notes' interview questions.

*Note (2026-12-04): for pattern PRs this review can now happen after the merge. Claude merges a pattern PR when it is low-danger and touches only the allowlisted files, and I review it through the milestone's tracking issue ([ADR 0006](docs/adr/0006-claude-merges-low-danger-pattern-prs.md)). Every other PR still waits for my review before the merge.*

## 12. Conventions to carry into CLAUDE.md

- Read `PLANNING-BRIEF.md`, `docs/ROADMAP.md` and the issue before starting.
- Stay within the issue's scope. Raise anything else as a suggested follow-up issue in the PR description.
- Every pattern PR delivers code, a proof test, interview notes and guide rows (section 3).
- Prefer clarity over cleverness: this is teaching code. Comment *why*, not *what*.
- Don't add libraries that hide the pattern being taught; hand-roll it, and mention the library in the notes.
- Don't add Azure, cloud services or front-end code.
- Keep the naive version in the demo's test project (`Naive/` folder, `Naive…` type names), never in its main code.
- Follow the demo layout in section 10.1: `ProofTests` with a Without_/With_ pair, `// PATTERN:` comments on the key lines, and a README in the shape given there.
  *Note (2026-12-31): the README no longer has a line limit ([ADR 0009](docs/adr/0009-demo-readmes-may-explain-the-pattern.md)).*
- Demos share no code. Don't add a shared library to remove copied types.
- If a decision in this brief has to change, add a short ADR in `docs/adr/` and update the brief.
- The root build files (`global.json`, `Directory.Build.props`, `Directory.Packages.props`) are the one thing demos share. They hold settings, never code.
- Never work on an issue with a `wayfinder:` label. If asked, reply once and stop.
- Don't edit `.github/workflows/`, `PLANNING-BRIEF.md`, `docs/adr/` or `global.json`, and don't change package versions, unless the issue says so.
- Run `dotnet build` and the demo's `dotnet test --project …` before pushing.
- Finish with a branch and a PR (or the Create-PR link). Never merge.
  *Note (2026-12-04): Claude now merges low-danger pattern PRs itself ([ADR 0006](docs/adr/0006-claude-merges-low-danger-pattern-prs.md)); `CLAUDE.md` holds the rule.*
- When the issue is unclear, ask in a comment instead of guessing.

## 13. Open questions for the kick-off

1. ~~Docker Compose now and Aspire later, or Aspire from the start?~~ Decided 2026-12-02: **Testcontainers only**, no Compose and no Aspire ([ADR 0002](docs/adr/0002-testcontainers-only-no-compose-or-aspire.md)).
2. Should the outbox crash proof use process-level simulation (stop the publisher) or an in-test fault hook?
3. ~~How should Claude be authenticated for the GitHub Action: an Anthropic API key or a Claude subscription token as a repository secret?~~ Decided 2026-12-02: a **subscription token**, $0 extra, owner-only `@claude` comments. See "How the Action is set up" in section 11. Superseded 2026-12-03: no Action, local sessions ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)).
4. ~~Should the junior-level patterns get short notes too, or only a mention in the guide?~~ Decided 2026-12-02: one combined **prerequisites note** (`docs/patterns/00-prerequisites.md`, all seven, no demos), written in M0, plus one line in the guide. See section 5.
5. ~~Any personal time budget per milestone to keep issues sized right?~~ Decided 2026-12-02: about **3 hours per week**.

## 14. Getting started

1. Create an empty GitHub repository and clone it.
2. Add `PLANNING-BRIEF.md` (this file) and `dotnet-senior-patterns.md` to the root and commit them.
3. Open Claude Code in the repository and start the kick-off: *"Read PLANNING-BRIEF.md and dotnet-senior-patterns.md. Run the kick-off planning: resolve the open questions with me, then create docs/ROADMAP.md, CLAUDE.md, the notes template, the PATTERN-GUIDE.md skeleton, and GitHub issues for M0 and M1. No application code yet."*
4. ~~After M0 is merged, run `/install-github-app` in Claude Code to set up the GitHub Action, choose the subscription token and only the `@claude` mention workflow, then start work by commenting `@claude` on an issue.~~ After M0 is merged, start each issue with a branch and `/implement` in a local Claude Code session ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)).
