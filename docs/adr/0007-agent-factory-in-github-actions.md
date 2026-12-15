# An agent factory in GitHub Actions, ported from ePostIt

[ADR 0004](0004-local-sessions-instead-of-the-claude-action.md) chose local Claude Code sessions over the @claude Action: no token, no secret, and no workflow with write access. On 2026-12-15 the owner asked for agents to run in GitHub Actions, the way the owner's ePostIt repository already does. We decided to **import ePostIt's agent factory**: a label starts an agent on a GitHub runner, and a second, memory-less agent reviews its PR. This supersedes ADR 0004's "no Claude workflow"; local `/implement` sessions stay available.

**What came over** (from ePostIt's `.claude/skills`, `.factory` and `.github`):

- `agent:implement` on an issue starts `agent-implement.yml`. An agent builds the ticket test-first, commits through `.githooks/pre-commit` (build and test the solution), and the workflow opens a draft PR from `agent/issue-<n>-<run id>`.
- The implementer adds `agent:review`, which starts `agent-review.yml`. A fresh agent reviews the diff against `CLAUDE.md` and the issue with the `code-review` skill, fixes what it can, posts a verdict and inline comments for the rest, and marks the PR ready.
- `.factory/run-agent.cs` starts Claude Code on a prompt; `factory-runner-tests.yml` tests it with a fake `claude`, at no cost.
- `.claude/skills` (`code-review`, `codebase-design`, `implement`, `pr`, `tdd`): a runner has no user-level skills, so the repo carries its own copies.
- `.github/setup-labels.ps1` creates the four `agent:*` labels.

**What changed on the way:**

- **Linux runners** (`ubuntu-24.04`, as CI). ePostIt runs on Windows for WinForms; here the M3 and M4 demos need Linux containers for Testcontainers ([ADR 0002](0002-testcontainers-only-no-compose-or-aspire.md)), which Windows runners can't run. Linux minutes also cost half of Windows minutes on this private repository.
- **The merge follows [ADR 0006](0006-claude-merges-low-danger-pattern-prs.md)**, checked by the workflow, not by the agent: Standards and Spec PASS, a two-way door, a **small** blast radius (ePostIt also allows medium), no finding left unfixed, every changed file on the allowlist, the branch up to date with `main`, a build and test on the runner, and CI's `build-and-test` green on the merged commit. Each merge adds a checkbox to the milestone's tracking issue, which only the owner closes.
- **`wayfinder:` issues are refused** by the workflow itself: it replies once and stops (`CLAUDE.md`).
- **Ask instead of guessing.** When a ticket is unclear, the implementer posts a question on the issue instead of building, as `CLAUDE.md` asks of every session.
- **No explore workflow.** ePostIt's `agent:explore` batches raw tickets, closes duplicates and sends easy ones on to the implementer unasked. Here tickets come out of wayfinder planning already explored, so it was left out.

## Considered Options

- **Keep local sessions only (ADR 0004)**: no secrets and no workflow with write access, but every ticket needs the owner's machine and a session the owner starts and watches.
- **The @claude mention Action from the kick-off**: one agent per comment, with no independent review and no merge gate; the factory's split between a builder and a memory-less reviewer is the stronger check, and it already runs in ePostIt.
- **Port ePostIt as it is (Windows, its merge rules)**: the Postgres and RabbitMQ demos' tests could not run, and its merge rule is looser than ADR 0006.

## Consequences

- Two repository secrets the owner sets: `CLAUDE_CODE_OAUTH_TOKEN` (`claude setup-token`, subscription billing, rotated yearly) and `FACTORY_PAT` (fine-grained, this repository only: Issues, Pull requests, Contents, Workflows and Actions read/write, with an expiry date). The PAT acts as the owner's account, so agent PRs and comments show the owner as author.
- Only collaborators can add a label, and only collaborators' comments reach the agent. The agent itself holds no GitHub token; the workflow's own steps push and merge.
- Runs cost Actions minutes and plan usage. One implement run takes about 10–30 minutes; a review adds a build, a test run and a wait for CI.
- The sequential rule of `docs/WORKING-WITH-CLAUDE.md` still holds, now by hand: label the next ticket once the previous PR is merged or left for the owner.
- The workflows are protected files (`CLAUDE.md`): agents never edit `.github/`, `.factory/`, `.githooks/` or `.claude/`, and the review rates any change there a large blast radius, so it never merges one.
- Reversible: deleting the two agent workflows and the secrets returns to ADR 0004.
