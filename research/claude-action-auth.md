# How can the @claude GitHub Action authenticate, and what does each option cost?

Research for [#6](https://github.com/clearwater1968/Senior-Net-Solution-Patterns/issues/6). Sources checked 2026-12-02. Primary sources only; each claim is linked to where it comes from.

## Authentication options

`anthropics/claude-code-action@v1` takes one of these credentials ([action.yml](https://github.com/anthropics/claude-code-action/blob/main/action.yml), [Claude Code GitHub Actions docs][gha]):

| Input | Secret | What it is |
| - | - | - |
| `anthropic_api_key` | `ANTHROPIC_API_KEY` | Claude API key from the [Claude Console](https://platform.claude.com) |
| `claude_code_oauth_token` | `CLAUDE_CODE_OAUTH_TOKEN` | Subscription OAuth token from `claude setup-token`. Works on Pro, Max, Ultra, Team and Enterprise plans |
| `anthropic_federation_rule_id` + `anthropic_organization_id` | none | Workload identity federation: the workflow's GitHub OIDC token is exchanged through a Console service account. Billed as API usage, with no long-lived secret |
| `use_bedrock` / `use_vertex` / `use_foundry` | cloud OIDC | Inference billed through your own cloud account ([cloud providers][cloud]) |

Facts about the subscription token ([authentication docs][auth]):
- `claude setup-token` opens the browser login and prints a **one-year** OAuth token. It does not save the token. The docs describe it as the method "for CI pipelines and scripts where browser login isn't available".
- It authenticates with your subscription and "requires a Pro, Max, Ultra, Team, or Enterprise plan". It can't start Remote Control sessions or use claude.ai connectors.
- It is tied to one person's subscription, so the docs recommend an API key for secrets shared across repositories ([gha][gha], "Set up for an organization").

## Setup

**Quick setup** ([gha][gha]): you need admin rights on the repo and `gh auth login`.
1. Run `claude` in the repo, then `/install-github-app`. This works only for github.com remotes.
2. Install the [Claude GitHub App](https://github.com/apps/claude) in the browser for this repo.
3. Choose **Set up GitHub Actions workflows**. You can deselect either the `@claude` mention workflow or the PR-review workflow.
4. Choose a credential: create a long-lived token with your subscription, or paste an API key. If Claude Code already has an API key, it skips this question and uses that key. The credential is saved as the `CLAUDE_CODE_OAUTH_TOKEN` or `ANTHROPIC_API_KEY` repo secret.
5. Claude Code pushes a branch with the workflow files and opens a PR. Merging that PR turns the workflows on.

**Manual setup** ([gha][gha]): install the app, add the secret yourself, and copy [examples/claude.yml](https://github.com/anthropics/claude-code-action/blob/main/examples/claude.yml) into `.github/workflows/`. For the subscription token, replace the `anthropic_api_key:` line with `claude_code_oauth_token: ${{ secrets.CLAUDE_CODE_OAUTH_TOKEN }}`.

The app asks for a broad permission set (Actions, Workflows, Administration read, repository hooks, and more), because one app serves several Claude features. GitHub doesn't let you accept only part of it. A custom GitHub App with only Contents, Issues and Pull requests is the alternative ([gha][gha], "GitHub App permissions").

## Cost and limits

Every run costs **GitHub Actions minutes** plus **model usage** ([gha][gha], "Manage costs").

- **GitHub minutes:** private repos on GitHub Free get $12/month of included compute. Linux runs at $0.006/min, so that is about 2,000 Linux minutes (our own arithmetic). Public repos run free on standard runners ([GitHub billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions)).
- **API key:** pay-as-you-go per token. The API has no free tier, and the smallest credit purchase is $5. Current list prices per million tokens, input/output: Sonnet 5.5 $2/$10, Opus 5.5 $4/$20, Haiku 5.5 $0.10/$0.50 for prompts up to 100k tokens. Prompt-cache hits cost a fraction of the input price ([pricing][pricing]). You can cap spend with Console workspace spend limits ([costs][costs]).
- **Subscription token:** "runs use your Claude subscription instead of API billing" ([gha][gha]). There is no per-token bill. CI usage draws from the **same limits as your interactive Claude and Claude Code use**: a five-hour session limit and a weekly limit on Pro and Max, weekly only on Ultra ([support: Pro/Max plan][support]). Past the limit you wait, or turn on usage credits, which are billed separately. Plan prices: Pro $20/mo ($17/mo billed annually), Max $100/mo, Ultra $200/mo ([pricing page](https://claude.com/pricing)).
- **Max/Ultra API credits don't help here.** Max includes $100/month of API credits and Ultra $200/month, but the docs list them as **not covering Claude Code**. Pro gets none ([API credits for subscribers][credits]). The Action runs Claude Code, which the docs say is "built on" the Agent SDK. The credits page lists the Agent SDK as covered and Claude Code as not, so which bucket an Action run falls into is unclear. We have not tested it.
- To limit spend: `--max-turns` and `--model` in `claude_args`, workflow `timeout-minutes`, concurrency limits, and a short `CLAUDE.md` ([gha][gha]).

## Terms of use for a personal subscription in CI

- Which terms apply depends on the plan. The Consumer Terms cover Free, Pro, Max and Ultra. The Commercial Terms cover Team, Enterprise and API users ([legal and compliance][legal]).
- Consumer Terms §3(7) forbid access "through automated or non-human means, whether through a bot, script, or otherwise", **except** via an API key "or where we otherwise explicitly permit it" ([Consumer Terms](https://www.anthropic.com/legal/consumer-terms), effective Oct 8 2025).
- Anthropic's own docs explicitly offer the subscription path for this Action, through `/install-github-app`, `claude setup-token` "for CI pipelines", and the `claude_code_oauth_token` input. Anthropic documents and ships this flow itself. We read that as the "explicitly permit" case, but no source says so in those words.
- The limits that do apply ([legal][legal]):
  - OAuth is "designed to support ordinary use of Claude Code".
  - Advertised Pro/Max/Ultra limits "assume ordinary, individual usage of Claude Code and the Agent SDK".
  - You may not route plan credentials "on behalf of" other users.
  - You may not share account credentials (Consumer Terms §2).
  - Anthropic "may enforce these restrictions without prior notice".
- For a solo owner using their own token on their own private repo, where only users with write access can trigger runs ([gha][gha], "Who can trigger runs"), this is individual use. Sharing the token across other people's repos, or letting other people trigger it, would not be.

## Keeping the Action off `wayfinder:*` issues

- The Action has **no exclude-label input**. Its trigger inputs are `trigger_phrase` (default `@claude`), `label_trigger` (default `claude`, used only on `issues: labeled`), and `assignee_trigger` ([action.yml](https://github.com/anthropics/claude-code-action/blob/main/action.yml), [usage.md](https://github.com/anthropics/claude-code-action/blob/main/docs/usage.md)).
- In interactive mode (no `prompt`), the Action responds only when the trigger phrase appears. Matching is whole-word. The phrase counts in comments, review comments, and the body or title of a newly opened issue ([gha][gha], [faq.md](https://github.com/anthropics/claude-code-action/blob/main/docs/faq.md)). A wayfinder issue whose text never says `@claude` will not trigger a run. Filtering on labels adds a second guard and also stops the runner from starting at all, which saves minutes.
- A recommended shape, using standard GitHub Actions expressions:

  ```yaml
  on:
    issue_comment:
      types: [created]
    pull_request_review_comment:
      types: [created]
    # leave out `issues:` so opened/labelled/assigned issues never start a run
  jobs:
    claude:
      if: >-
        contains(github.event.comment.body, '@claude') &&
        !contains(join(github.event.issue.labels.*.name, ','), 'wayfinder:')
  ```

  `contains()` on a string is a case-insensitive substring match. For `pull_request_review_comment` events, `github.event.issue` is empty, so the label check passes there. This is our reading of GitHub's expression semantics and has not been run.
- Another option is a non-default `trigger_phrase`, such as `/claude-do`, that wayfinder text would never contain.

## Options compared

| | API key | Subscription OAuth token |
| - | - | - |
| Secret | `ANTHROPIC_API_KEY` | `CLAUDE_CODE_OAUTH_TOKEN` (expires after 1 year) |
| How you get it | Console, buy at least $5 in credits | `claude setup-token`, or the choice offered in `/install-github-app` |
| Billing | Per token. A light solo workload probably costs a few dollars a month (estimate, not measured) | $0 extra on top of a plan you already pay for ($20+/mo) |
| Limits | Console spend cap and API rate tiers | Shares 5-hour and weekly limits with your interactive Claude Code use |
| Terms | Commercial Terms. Automated access explicitly allowed | Consumer Terms. Anthropic documents and ships this flow; limited to ordinary, individual use |
| Fits | Shared or org secrets; predictable separate budget | One person, one repo |
| Risk | Unbounded spend unless capped | CI runs can use up the quota you need for interactive study sessions |

Both options also use GitHub Actions minutes from the same allowance.

## Implications for the decision (#7)

- If a Claude plan is already paid for, the subscription token adds no cost. The trade-off is that `@claude` runs eat into the same 5-hour and weekly budget as the ~3 h/week of interactive work. An API key keeps CI separate and visible in dollars, but it needs a prepaid balance and a spend cap.
- Max/Ultra API credits probably don't cover Action runs, so don't count on them to make the API-key option free.
- The token expires after a year, so plan to rotate it.
- Whichever option is chosen, the label guard above and `--max-turns` and `timeout-minutes` apply the same way. Keeping `issues:` events out of `on:` is the cheapest way to keep wayfinder issues safe.
- Open questions to settle in grilling: is there an existing plan, and which tier? How many `@claude` runs per week are expected? Is a hard dollar cap (API) preferred over a soft quota (subscription)?

[gha]: https://code.claude.com/docs/en/github-actions
[auth]: https://code.claude.com/docs/en/authentication#generate-a-long-lived-token
[cloud]: https://code.claude.com/docs/en/github-actions-cloud-providers
[costs]: https://code.claude.com/docs/en/costs
[legal]: https://code.claude.com/docs/en/legal-and-compliance
[pricing]: https://platform.claude.com/docs/en/about-claude/pricing
[credits]: https://platform.claude.com/docs/en/about-claude/api-credits-for-subscribers
[support]: https://support.claude.com/en/articles/11145838-using-claude-code-with-your-pro-or-max-plan
