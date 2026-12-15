# Factory runner tests

`.factory/run-agent.cs` starts Claude Code for the agent workflows. Its tests
are in `.factory/test/run-agent.tests.cs`. They replay a recorded Claude Code
run through a fake `claude` (`.factory/test/fake-claude.sh` on Linux,
`.factory/test/fake-claude.cmd` on Windows), so they call no model, need no
secrets and cost nothing. On GitHub they run on Linux, like the agent
workflows.

The tests are outside `SeniorNetPatterns.slnx`. CI's `dotnet test` and the
pre-commit hook do not run them.

## Run them on your machine

From the repository root:

```powershell
dotnet run .factory/test/run-agent.tests.cs
```

Each test prints `pass` or `FAIL` with the reason. The run ends with "All tests
passed." and exit code 0, or with a list of the failed tests and exit code 1.
It takes about 15 seconds.

## Run them on GitHub

`.github/workflows/factory-runner-tests.yml` runs the tests:

- on a push, to any branch, that changes `.factory/**` or the workflow file
- on a pull request that changes the same files
- whenever you start it by hand: **Actions**, then **Factory — Runner
  Tests**, then **Run workflow**

A push that changes nothing in those paths, such as a change in `demos/`
only, does not start it.

## See the result on GitHub

- **On the commit.** A yellow dot while it runs, then a green ✓ or a red ✗.
  Click it to open the run.
- **In the Actions tab.** Pick **Factory — Runner Tests** on the left. In a
  failed run, the "Run the runner tests" step shows which test failed and why.
- **On a pull request.** It appears under the PR's checks.
- **By email.** GitHub emails you by default when a run you started fails.
  Change this in your GitHub notification settings, under Actions.
- **From the terminal**, with the GitHub CLI:

  ```powershell
  gh run list --workflow factory-runner-tests.yml
  ```

  ```powershell
  gh run watch
  ```

  ```powershell
  gh run view --log-failed
  ```

  The first lists recent runs and their results. `gh run watch` follows a run
  as it goes. `gh run view --log-failed` prints the log of the failed steps
  only.

A failing check does not stop a pull request from being merged: checks are
advisory in this repository ([ADR 0003](adr/0003-ci-is-advisory-no-required-check.md)).

## When Claude Code changes its output

`.factory/test/stream.jsonl` is a real run, cut down to the fields the runner
reads. When Claude Code changes its output format, record a new one and trim
it the same way. Remove local paths and anything else about the machine or
the account. The command is in the header of `run-agent.tests.cs`.
