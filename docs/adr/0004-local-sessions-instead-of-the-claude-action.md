# Local Claude Code sessions instead of the @claude Action

*Note (2026-12-15): superseded in part by [ADR 0007](0007-agent-factory-in-github-actions.md). Agents now also run in GitHub Actions, started by the `agent:implement` label; local `/implement` sessions stay available.*

The kick-off (2026-12-02, issues #6, #7 and #11) planned to install the @claude GitHub Action in M0 step 3 (#23): the owner comments `@claude` on an issue, an Action run builds it and opens a PR. On 2026-12-03 we decided **not to install the Action**. Every issue, M1 onwards included, is built in a **local Claude Code session**: the owner creates a branch, runs `/implement` on the issue, and Claude finishes with a PR. The owner reviews and merges by hand, as in M0.

## Considered Options

- **The @claude Action, as planned**: work can start from a comment on the phone and runs without the owner's machine. But it needs a subscription token with a yearly rotation, a repo secret, and a workflow full of guards (owner-only, `wayfinder:` filter, one run at a time, 30-minute and 40-turn caps), all to make unattended runs safe. With no branch protection on `main` ([ADR 0003](0003-ci-is-advisory-no-required-check.md)), it would also be the one thing with write access that could push to `main` unseen.

## Consequences

- No token, no secret, no rotation date and no Claude workflow file. `ci.yml` is the only workflow.
- The owner picks the model per session; the Action's fixed model, turn cap and timeout no longer apply.
- Questions are answered in the session as the work happens, instead of as PR review comments. The PR description stays the written record of the decisions and trade-offs.
- `/implement` commits to the current branch, so **create the issue's branch first**. `CLAUDE.md` still requires a branch and a PR, and never a merge by Claude.
- Issues stay self-contained (brief section 11): each local session also starts without memory.
- The `wayfinder:` rule stays, enforced by `CLAUDE.md` instead of the workflow's `if:`.
- Reversible: installing the Action later is one PR, using #23's original guard list.
