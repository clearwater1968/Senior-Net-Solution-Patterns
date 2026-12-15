# Claude merges low-danger pattern PRs; the owner reviews after the merge

Until M2, Claude never merged: the owner reviewed every PR before merging it (brief section 11, "My review is the learning step"; [ADR 0004](0004-local-sessions-instead-of-the-claude-action.md)). In the M3 planning (2026-12-04, #62) the owner asked for the review to move after the merge for pattern PRs, so a milestone's PRs don't queue up behind one review sitting. We decided that **Claude merges a pattern PR itself when it is low-danger, and the owner reviews it after the merge** through one tracking issue per milestone.

**Conditions (all must hold):**

- `/pr`'s Merge Danger says a two-way door with a small blast radius;
- CI `build-and-test` is green on the PR's latest commit;
- the code review ran, and every finding is fixed or explained in the PR description;
- `dotnet build` and the demo's `dotnet test` passed locally.

**File allowlist, the objective gate.** Every changed file is in one of these places:

- `demos/NN-name/**`;
- `docs/patterns/NN-name.md`;
- `PATTERN-GUIDE.md`;
- `SeniorNetPatterns.slnx`;
- `Directory.Packages.props`, new package lines only, with no version changes.

Anything else leaves the PR to the owner: `CLAUDE.md`, the brief, `docs/adr/`, `.github/workflows/`, `global.json`, `Directory.Build.props`, `README.md`, `docs/ROADMAP.md`, `GLOSSARY.md`. The allowlist exists because `/pr` rates Claude's own code: a check Claude can't argue with sits beside the rating. So pattern PRs get merged, while rule-change PRs and a milestone's closing PR wait for the owner.

**If a condition fails,** the PR stays open for the owner, and Claude says which condition failed.

**Review after the merge:**

- With the first merge of a milestone, Claude creates one tracking issue, for example "Review the merged M3 PRs", with no `ready-for-agent` or `wayfinder:` label.
- Claude adds a checkbox linking each PR it merges.
- The owner ticks each box after reading the PR and closes the issue when all are ticked. Questions go in as comments there or as new issues.
- The next milestone's lessons ticket checks that the issue is closed.

*Note (2026-12-14): only the owner closes the tracking issue; a session adds checkboxes but never closes it. Claude sessions use the owner's `gh` account, so GitHub can't show who closed an issue, and M3's tracking issue #84 was closed before four of its five PRs were merged, with their boxes unticked. Decided in the M3 lessons ticket (#86).*

**Order:** one PR at a time, in ticket order, with a merge commit.

- After each merge, Claude updates the next PR from `main`, resolves conflicts on that branch and waits for CI to go green again.
- A PR waiting for the owner holds back only the PRs that depend on it.

**Scope:** any session in this repo that finishes with `/pr` (`/implement-spec` or `/implement`). The shared `implement-spec` and `pr` skills are unchanged; the rule lives in this repo's `CLAUDE.md`.

*Note (2026-12-15): the review workflow of [ADR 0007](0007-agent-factory-in-github-actions.md) applies the same conditions and allowlist to the PRs the agent factory opens, checked by the workflow. It accepts only a small blast radius, and adds the checkbox to the tracking issue after each merge.*

## Considered Options

- **The owner merges everything (the old rule)**: the review stays before the merge, but every pattern PR waits for a review sitting, and the next PR's conflicts with `main` pile up meanwhile.
- **Claude merges on `/pr`'s rating alone, with no allowlist**: simpler, but `/pr` would be the only judge of code Claude wrote itself, and a PR that also edits `CLAUDE.md`, an ADR or a workflow could rate itself low-danger.

## Consequences

- The learning step still happens, after the merge. The tracking issue keeps it from being skipped: the next milestone checks that it is closed.
- A merged PR that turns out wrong is fixed with a follow-up PR or a revert, which the allowlist keeps cheap: only one demo, its note and its guide rows can change.
- Pattern PRs don't touch the status tables in `README.md` and `docs/ROADMAP.md`, which are outside the allowlist. One closing ticket per milestone updates them, and the owner merges it.
- [ADR 0003](0003-ci-is-advisory-no-required-check.md) and [ADR 0004](0004-local-sessions-instead-of-the-claude-action.md) mention "never merge" as a consequence; for pattern PRs that meet this ADR's conditions, this ADR replaces it. Claude still never pushes to `main`: a merge goes through the PR.
- Reversible: going back to "the owner merges everything" is one line in `CLAUDE.md` and a superseding ADR.
