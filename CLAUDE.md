# CLAUDE.md

Rules for every Claude session in this repo. The reasons live in [PLANNING-BRIEF.md](PLANNING-BRIEF.md); the terms (demo, proof test, naive version, pattern note, prerequisites note, OrderFlow) are defined in [GLOSSARY.md](GLOSSARY.md). Progress and build order are in [docs/ROADMAP.md](docs/ROADMAP.md).

## How work starts

- Work starts when the owner opens a local Claude Code session on an issue, usually with `/implement`. Assigning or commenting on an issue starts nothing: there is no @claude Action ([ADR 0004](docs/adr/0004-local-sessions-instead-of-the-claude-action.md)).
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
- An issue may set a different proof shape; follow it (for example #17 has two proof pairs, and #9 has a single test).
- `// PATTERN:` comments mark the one to three lines where the pattern happens, and say why.
- The demo `README.md` is at most ~8 lines: what it shows, the run command (`dotnet test --project demos/NN-name/<Name>.Tests`), links to the pattern note, guide row and proof test.
- Add both projects to `SeniorNetPatterns.slnx` in one call: `dotnet sln SeniorNetPatterns.slnx add --solution-folder demos/NN-name --include-references false demos/NN-name/<Name> demos/NN-name/<Name>.Tests`. On SDK 11.0.100, leave out the leading slash (`/demos/NN-name/` fails; the folder still comes out as `/demos/NN-name/`), and keep `--include-references false`: without it, adding the test project also re-adds the project it references, which fails with "already contains a project with the filename" and leaves the test project out.

## Code rules

- Prefer clarity over cleverness: this is teaching code. Comment why, not what.
- Demos share no code. Copy small types on purpose; keep them copied rather than adding a shared library.
- A type copied from another demo starts with a one-line comment naming the source demo. It is still a copy: no project reference.
- The root build files (`global.json`, `Directory.Build.props`, `Directory.Packages.props`) are the one thing demos share. They hold settings, never code.
- Hand-roll the pattern being taught. Libraries that hide it (MediatR, MassTransit, ErrorOr and the like) get a mention in the pattern note only.
- Everything runs locally and in CI: no Azure or other cloud services, no front-end code.

## Protected files

Don't edit `.github/workflows/`, `PLANNING-BRIEF.md`, `docs/adr/` or `global.json`, and don't change package versions, unless the issue says so. If a decision in the brief has to change, add a short ADR in `docs/adr/` and update the brief.

## Finishing

- Run `dotnet build` and the demo's `dotnet test --project …` before pushing.
- Finish with a branch and a PR (or the Create-PR link). Never merge: the owner's review is the learning step.
- The PR description explains the decisions and trade-offs made, not just what changed.
