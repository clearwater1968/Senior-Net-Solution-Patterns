# Vertical slices gets a proof pair, not a single test

The brief ([section 10.1](../../PLANNING-BRIEF.md#101-inside-a-demo-decided-at-the-kick-off-2026-12-02)) used pattern #9 Vertical slices as its example of a demo where a naive version makes no sense, so it would prove itself with a single architecture test. In the M2 planning (2026-12-03, #45) we decided that **#9 gets a proof pair** like every other demo. The test project's `Naive/` folder holds two slices where the cancel-order handler reuses the place-order slice's request type. The same slices rule runs against these naive types and must fail (`Without_…`), then against the demo's own slices and must pass (`With_…`). An architecture test that has never been seen failing proves little: a typo in the namespace prefix makes it pass by checking nothing.

## Considered Options

- **A single test, as the brief planned**: one test runs the rule against the demo and passes. It is shorter, but nothing shows that the rule can fail at all, so a wrong prefix or an empty set of types looks the same as a clean design.

## Consequences

- Both tests call one private helper that holds the rule, so the rule that is seen failing is the same rule that passes.
- The naive version is just types in the test project, with no HTTP, so #9's test project does not need `Microsoft.AspNetCore.Mvc.Testing`.
- The brief's section 10.1 and `CLAUDE.md` no longer use #9 as the single-test example. The single-test rule stays for a future pattern where a naive version really makes no sense.
