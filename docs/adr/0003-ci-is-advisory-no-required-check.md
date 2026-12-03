# CI is advisory: no required check on `main`

The brief ([section 10.2](../../PLANNING-BRIEF.md#102-build-and-ci-decided-at-the-kick-off-2026-12-02)) planned for the owner to make CI's `build-and-test` job a required check on `main`. While working on #23 (2026-12-03) we found that GitHub Free does not offer branch protection or rulesets on a **private** repository: the API answers 403, "Upgrade to GitHub Pro or make this repository public". We decided to keep the repo private and treat CI as **advisory**: it runs on every PR and every push to `main`, and the owner checks that it is green before merging. Nothing enforces it.

## Considered Options

- **Make the repo public**: branch protection becomes free, but the work, the issues and the commit history become public. That is a separate choice from CI and doesn't need to be made for it.
- **GitHub Pro**: a monthly cost for a personal learning repo, only to enforce something the owner already checks in every review.

## Consequences

- The owner's review is already the gate for every merge (brief section 11, "My review is the learning step"). Checking that `build-and-test` is green becomes part of that review.
- `main` has no protection against a force-push or a direct push. Only `CLAUDE.md` ("finish with a branch and a PR, never merge") keeps a Claude session off `main`. Work is done in local sessions ([ADR 0004](0004-local-sessions-instead-of-the-claude-action.md)), so nothing pushes without the owner's machine. If a push to `main` happens anyway, revert it.
- If the repo becomes public or moves to a paid plan, add the required check and a protection rule for `main`, and mark this ADR as superseded.
