# Working with the @claude Action

How M1+ work gets done in this repo. The rules the Action follows are in [`CLAUDE.md`](../CLAUDE.md); why it is set up this way is in [brief section 11](../PLANNING-BRIEF.md#11-way-of-working).

## The loop

1. The owner comments `@claude` on an issue. Nothing else starts a run: not opening, editing, labelling or assigning an issue, and not a comment by anyone else.
2. One run starts (one at a time; a second comment waits). Claude reads the brief, the roadmap and the issue, and works on a branch.
3. Claude opens a PR, or posts a Create-PR link, that closes the issue.
4. The owner reviews it: reads the code and the pattern note, and asks questions as review comments with `@claude` in them. **This review is the learning step.**
5. The owner merges. Claude never merges.

Issues with a `wayfinder:` label are never worked on: an `@claude` comment there starts no run.

## Comments to write

- To start an issue: `@claude please implement this issue.` The issue already holds the scope, so keep the comment short.
- To change a PR: comment on the PR or on a line, saying what to change and why, for example `@claude rename NaiveStock to NaiveReserveStock to match the brief.`
- To ask: `@claude why does the proof test use two DbContexts?` Claude answers in a comment and changes nothing unless asked.

## While a run works

- Claude posts a comment with a progress checklist and updates it as it goes. The run shows in the repo's **Actions** tab under **Claude Code**.
- CI runs on the PR like on any other. Check that `build-and-test` is green before merging: GitHub doesn't enforce it on this private repo ([ADR 0003](adr/0003-ci-is-advisory-no-required-check.md)).

## When a run stops

A run stops at the plan's usage limit (paid usage credits are off), after **30 minutes**, or after **40 turns**. The progress comment then shows where it ended, and the branch keeps any commits it pushed.

- Usage limit: wait for the limit to reset, then comment `@claude continue` on the PR or issue.
- Timeout or max turns: the task was too big for one run. Comment `@claude continue with <the next part>`, or split the issue.

## Links

- [Claude Code GitHub Actions](https://code.claude.com/docs/en/github-actions): setup, configuration and troubleshooting.
- [anthropics/claude-code-action](https://github.com/anthropics/claude-code-action): the action's inputs and examples.
- Token rotation: the date is on the roadmap's [@claude Action token](ROADMAP.md#claude-action-token) line.
