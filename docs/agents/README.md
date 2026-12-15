# The agent factory on GitHub

Agents (Claude Code) can build a ticket on a GitHub runner instead of in a local session. You start one with a label; it works on its own and comes back with a pull request. Why it exists and what it replaced: [ADR 0007](../adr/0007-agent-factory-in-github-actions.md). It was ported from the ePostIt repository.

| Agent | Label | Add it to | What you get back |
|---|---|---|---|
| Implementer | `agent:implement` | an issue | a draft pull request from `agent/issue-<n>-<run id>`, handed to the reviewer |
| Reviewer | `agent:review` | a pull request | fixes as commits, a verdict comment, inline comments for what it left, the PR marked ready, and a merge when every [ADR 0006](../adr/0006-claude-merges-low-danger-pattern-prs.md) rule holds |

```mermaid
flowchart LR
    I[Issue] -- "agent:implement" --> IM[Implementer]
    IM -- "unclear ticket" --> Q([Question on the issue])
    Q -- "you answer, re-add agent:implement" --> IM
    IM --> PR[Draft pull request]
    PR -- "agent:review, added by the implementer" --> RV[Reviewer]
    RV -- "every ADR 0006 rule holds" --> M([Merged, added to the tracking issue])
    RV -- "otherwise" --> O([Left for the owner, with what stopped it])
```

## Set it up once

1. **Claude token.** Run `claude setup-token` and save the token as the repository secret `CLAUDE_CODE_OAUTH_TOKEN` (**Settings → Secrets and variables → Actions**). It bills your Claude plan; set a reminder to rotate it within a year.
2. **Factory token.** Create a fine-grained personal access token for this repository only, with **Issues, Pull requests, Contents, Workflows and Actions** set to read and write, and an expiry date. Save it as `FACTORY_PAT`. The workflows push, open PRs, label and merge with it, so these show your account as the author. The built-in `GITHUB_TOKEN` can't do the job: a label it adds starts no workflow, so the hand-off to the reviewer would never happen.
3. **Labels.** From the repository root, with `gh` signed in:

   ```powershell
   ./.github/setup-labels.ps1
   ```

   It creates `agent:implement`, `agent:review`, `agent:in-progress` and `agent:blocked`. A workflow can't create the label that starts it.

## Use it

- **Build a ticket:** add `agent:implement` to a `ready-for-agent` issue. One ticket at a time, in ticket order ([WORKING-WITH-CLAUDE.md](../WORKING-WITH-CLAUDE.md#building-a-milestone)): add the label to the next ticket once the previous PR is merged or left for you.
- **Issues with a `wayfinder:` label are refused:** the workflow replies once and stops.
- **While it runs**, the issue or PR carries `agent:in-progress`. A comment on the issue links the run's logs when it ends.
- **A question instead of a PR:** when the ticket is unclear, the implementer asks on the issue instead of guessing. Answer in a comment, then re-add `agent:implement`. Only comments from people with write access reach the agent.
- **Review again,** or review a PR you wrote yourself: add `agent:review` to it.
- **After a merge,** the PR gets a checkbox on the milestone's tracking issue ("Review the merged M4 PRs"). Read the PR, tick the box, and close the issue when every box is ticked. Only you close it.

## When something fails

| You see | What happened | What to do |
|---|---|---|
| `agent:blocked` on an issue | the implementer failed, or asked a question | read its comment; answer or fix, then re-add `agent:implement` |
| `agent:blocked` on a PR | the review failed, or someone pushed to the branch during the review | read the verdict; a rejected push opens a second PR with the fixes, so keep one of the two |
| "Not merged automatically" on a PR | an ADR 0006 rule failed; the comment lists which | read the PR and merge it yourself, or fix it and re-add `agent:review` |
| "The branch is behind `main`" | another PR merged first | update the branch from `main`, then re-add `agent:review` |

## How it works

- `.github/workflows/agent-implement.yml` and `agent-review.yml` run on `ubuntu-24.04`, like CI, so the Postgres and RabbitMQ demos' Testcontainers tests run. Their header comments explain every step and where each token goes.
- Both start Claude Code with `dotnet run .factory/run-agent.cs -- <prompt.md>`. The prompts are `.factory/implement/prompt.md` and `.factory/review/prompt.md`; they send the agent to `CLAUDE.md` for the rules. `CLAUDE_MODEL` on the agent's step picks the model.
- Every commit an agent makes goes through `.githooks/pre-commit`, which builds the solution and runs all its tests.
- The reviewer is memory-less: a cold checkout, the diff, `CLAUDE.md` and the issue, nothing from the implementer's run. It uses the repo's `code-review` skill, and `.factory/review/build-review.cs` turns its unfixed findings into one review with inline comments.
- The repo carries its own skills in `.claude/skills/` (`code-review`, `codebase-design`, `implement`, `pr`, `tdd`), because a runner has no user-level skills.
- The runner's own tests: [factory-runner-tests.md](../factory-runner-tests.md).
