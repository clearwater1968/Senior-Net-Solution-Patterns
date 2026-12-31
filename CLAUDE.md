# CLAUDE.md

Rules for every Claude session in this repo. The reasons live in [PLANNING-BRIEF.md](PLANNING-BRIEF.md); the terms (demo, proof test, naive version, pattern note, prerequisites note, OrderFlow) are defined in [GLOSSARY.md](GLOSSARY.md). Progress and build order are in [docs/ROADMAP.md](docs/ROADMAP.md).

## How work starts

- Work starts in one of two ways:
  - the owner opens a local Claude Code session on an issue, usually with `/implement`;
  - the owner adds the `agent:implement` label, and the agent factory builds the issue on a GitHub runner, opens a draft PR and hands it to the review workflow ([ADR 0007](docs/adr/0007-agent-factory-in-github-actions.md), [docs/agents/README.md](docs/agents/README.md)). In a factory run, `.factory/implement/prompt.md` says how the work leaves the runner: commit only, and the workflow pushes, opens the PR and decides on the merge.
- Assigning an issue or commenting `@claude` starts nothing.
- Work on the issue's own branch, never on `main`. If the session starts on `main`, create the branch before the first commit.
- Never work on an issue with a `wayfinder:` label. If asked to, reply once and stop.

## Before you start

- Read [PLANNING-BRIEF.md](PLANNING-BRIEF.md), [docs/ROADMAP.md](docs/ROADMAP.md) and the issue.
- When the issue is unclear, ask in a comment instead of guessing.
- Stay within the issue's scope. Raise anything else as a suggested follow-up issue in the PR description.

## What a pattern PR delivers

All four, in one PR ([brief section 3](PLANNING-BRIEF.md#3-what-done-means-for-each-pattern)):

1. **Working code**: a standalone demo in `demos/NN-name/`, the smallest code that shows the pattern, using OrderFlow nouns.
2. **Proof test**: the `ProofTests` pair described below.
3. **Pattern note**: `docs/patterns/NN-name.md`, from the template [`docs/patterns/_TEMPLATE.md`](docs/patterns/_TEMPLATE.md).
4. **Guide rows**: one or more symptom rows in the root `PATTERN-GUIDE.md`, linking note, demo and proof test.

- **Guide-row rule:** each row's symptom is written from the reader's side ("my X does Y"), carries the note · demo · proof links, and a pattern gets at most 3 rows.
- **Framework-fact rule:** every claim about framework behaviour in a pattern note is either shown by a test in the demo or linked to Microsoft Learn.

## Demo layout

Follow [brief section 10.1](PLANNING-BRIEF.md#101-inside-a-demo-decided-at-the-kick-off-2026-12-02):

- `demos/NN-name/` holds `README.md`, a class library (or a Minimal API for HTTP-edge patterns) and its xUnit v3 test project. The folder keeps the pattern number, not the build position.
- Project names are the pattern name in PascalCase (`OptimisticConcurrency`, `OptimisticConcurrency.Tests`), with no `src/` or `tests/` levels. Namespaces match project names.
- One `ProofTests` class with a pair of tests, both passing:
  - `Without_<pattern>_<bad outcome>` runs the naive version and asserts the problem happens.
  - `With_<pattern>_<good outcome>` runs the demo's code and asserts the fix.
  - Where a naive version makes no sense, one test that fails if the pattern is removed.
- The naive version lives in the test project's `Naive/` folder, with type names starting with `Naive`, never in the demo's main project.
- Only the proof tests, plus a few extra tests where the pattern has variants (for example one per strategy in #3).
- An issue may set a different proof shape; follow it (for example #17 has two proof pairs).
- `// PATTERN:` comments mark the one to three lines where the pattern happens, and say why.
- The demo `README.md` has no line limit ([ADR 0009](docs/adr/0009-demo-readmes-may-explain-the-pattern.md)). Its shape, in this order: a quick memo (the essence and the one rule to remember), what the demo shows (naive against correct), the run command (`dotnet test --project demos/NN-name/<Name>.Tests`), links to the pattern note, guide row and proof test, then Mermaid diagrams, and a further section only for a question the reader is likely to ask next. The pattern's trade-offs and interview questions stay in the note. The framework-fact rule covers the README too. Example: [demo 01](demos/01-dependency-injection/README.md).
- Add both projects to `SeniorNetPatterns.slnx` in one call: `dotnet sln SeniorNetPatterns.slnx add --solution-folder demos/NN-name --include-references false demos/NN-name/<Name> demos/NN-name/<Name>.Tests`. On SDK 11.0.100, leave out the leading slash (`/demos/NN-name/` fails; the folder still comes out as `/demos/NN-name/`), and keep `--include-references false`: without it, adding the test project also re-adds the project it references, which fails with "already contains a project with the filename" and leaves the test project out.

## Code rules

- Prefer clarity over cleverness: this is teaching code. Comment why, not what.
- Demos share no code. Copy small types on purpose; keep them copied rather than adding a shared library.
- A type copied from another demo starts with a one-line comment naming the source demo. It is still a copy: no project reference.
- The root build files (`global.json`, `Directory.Build.props`, `Directory.Packages.props`) are the one thing demos share. They hold settings, never code.
- Hand-roll the pattern being taught. Libraries that hide it (MediatR, MassTransit, ErrorOr and the like) get a mention in the pattern note only.
- Everything runs locally and in CI: no Azure or other cloud services, no front-end code.
- Every guard or branch in a demo's main project is exercised by a test; otherwise leave it out.

## Protected files

Don't edit `.github/`, `.factory/`, `.githooks/`, `.claude/`, `PLANNING-BRIEF.md`, `docs/adr/` or `global.json`, and don't change package versions, unless the issue says so. If a decision in the brief has to change, add a short ADR in `docs/adr/` and update the brief.

## Finishing

- Run `dotnet build` and the demo's `dotnet test --project …` before pushing.
- Finish with a branch and a PR (or the Create-PR link).
- The PR description explains the decisions and trade-offs made, not just what changed.
- Pattern PRs don't touch the status tables in `README.md` and `docs/ROADMAP.md`; one closing ticket per milestone updates them.

### Merging ([ADR 0006](docs/adr/0006-claude-merges-low-danger-pattern-prs.md))

Merge the PR yourself, with a merge commit, only when all of these hold:

- `/pr`'s Merge Danger says a two-way door with a small blast radius.
- CI `build-and-test` is green on the PR's latest commit.
- The code review ran, and every finding is fixed or explained in the PR description.
- `dotnet build` and the demo's `dotnet test` passed locally.
- Every changed file is in the allowlist: `demos/NN-name/**`, `docs/patterns/NN-name.md`, `PATTERN-GUIDE.md`, `SeniorNetPatterns.slnx`, or `Directory.Packages.props` with new package lines only (no version changes). Any other file (`CLAUDE.md`, the brief, `docs/adr/`, `.github/`, `.factory/`, `.githooks/`, `.claude/`, `global.json`, `Directory.Build.props`, `README.md`, `docs/ROADMAP.md`, `GLOSSARY.md`) leaves the PR to the owner.

The factory's review workflow applies the same conditions to its PRs and checks them itself ([ADR 0007](docs/adr/0007-agent-factory-in-github-actions.md)).

If any condition fails, don't merge: leave the PR open for the owner and say which condition failed.

After a merge:

- With the milestone's first merge, create one tracking issue, for example "Review the merged M3 PRs", with no `ready-for-agent` or `wayfinder:` label. Add a checkbox linking each PR you merge. The owner ticks the boxes after reading each PR and closes the issue.
- Never close the tracking issue, even when every box is ticked: only the owner closes it. Sessions use the owner's `gh` account, so GitHub can't show who closed it.
- Merge one PR at a time, in ticket order. Before merging the next PR, update it from `main`, resolve conflicts on its branch and wait for CI to go green again.
- A PR waiting for the owner holds back only the PRs that depend on it.
