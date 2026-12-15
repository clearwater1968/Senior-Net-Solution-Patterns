# Working with Claude

How an issue gets built in this repo: one local Claude Code session per issue, described below, or the agent factory on GitHub, started by the `agent:implement` label ([docs/agents/README.md](agents/README.md), [ADR 0007](adr/0007-agent-factory-in-github-actions.md)). Both follow the same rules and the same one-ticket-at-a-time order. The rules every session follows are in [`CLAUDE.md`](../CLAUDE.md); the reasons are in [brief section 11](../PLANNING-BRIEF.md#11-way-of-working).

## The loop

1. Update `main` and create the issue's branch: `git switch main`, `git pull`, `git switch -c <nn-short-name>`. `/implement` commits to whatever branch is checked out, so the branch comes first.
2. Start a Claude Code session in the repo and run `/implement #NN`. Claude reads the brief, the roadmap and the issue, builds it test-first, runs a code review and commits.
3. Ask Claude to push and open the PR, with the description written by `/pr`. The description records the decisions and trade-offs.
4. Review the PR: read the code and the pattern note, and ask about anything unclear. **This review is the learning step**, before the merge or, for a PR Claude merged, after it (step 5).
5. Claude merges the PR itself when [ADR 0006](adr/0006-claude-merges-low-danger-pattern-prs.md)'s conditions hold: `/pr` rates it a two-way door with a small blast radius, CI's `build-and-test` is green, every code-review finding is fixed or explained, the local build and test passed, and every changed file is on the pattern-PR allowlist. Claude then adds the PR to the milestone's tracking issue (for example "Review the merged M3 PRs"): review it from there, tick its box, and close the issue when every box is ticked. Only you close it: a session never does. Otherwise the PR waits for you, and Claude says which condition failed: check that `build-and-test` is green (GitHub doesn't enforce it: [ADR 0003](adr/0003-ci-is-advisory-no-required-check.md)), then merge it yourself.

Issues with a `wayfinder:` label are never worked on: Claude replies once and stops.

## Building a milestone

A milestone's tickets are built one at a time, in ticket order, with no integration branch (decided in #86, after M3's integration branch cost seven merge-from-`main` commits and two "add the packages if missing" fixups):

- The rule-change ticket, if there is one, goes first, and you merge it before any pattern PR.
- Each pattern ticket gets its own branch off an up-to-date `main`, runs through the loop above, and is merged before the next ticket's branch is cut.
- A PR left for you (step 5) doesn't block the next pattern: the next branch starts from `main` without it. Any conflict on `SeniorNetPatterns.slnx` or `PATTERN-GUIDE.md` is resolved when the waiting PR is updated from `main`.
- The closing "mark done" ticket comes last, and you merge it.

## What to say

- To start: `/implement #24`. The issue holds the scope, so nothing else is needed.
- To change something: say what and why, for example `rename NaiveStock to NaiveReserveStock to match the brief`.
- To learn: `why does the proof test use two DbContexts?` Claude answers and changes nothing unless asked.
- To keep a question on record, ask it as a PR review comment, then paste it into the session.

## While a session works

- The task list under Claude's latest message shows the plan and the current step.
- Claude may ask when the issue is unclear, rather than guess. Answer in the session, or update the issue if the answer changes its scope.

## When a session stops

- Usage limit reached: wait for the reset, then say `continue`. The branch keeps every commit made so far.
- Session closed or context lost: start a new session on the same branch, and say which issue and what is left.
- Too big for one sitting: split the issue, and finish the PR for the part that is done.

## Links

- [Claude Code docs](https://code.claude.com/docs/en/overview): sessions, skills and slash commands.
