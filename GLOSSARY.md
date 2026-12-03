# Senior .NET Patterns

A learning repository with one small, self-contained demo for each of the 20 senior .NET patterns, all set in a shared made-up business.

## Language

**Demo**:
The folder for one pattern (`demos/NN-name/`), containing its code, its proof test, and a link to its pattern note. A demo shares no code with any other demo.
_Avoid_: Kata, exercise, sample, OrderFlow app

**Proof test**:
The test inside a demo that shows the problem without the pattern and the fix with it, or at least fails if the pattern is removed.
_Avoid_: Demo test, example test

**Naive version**:
The same feature as the demo, written the obvious way without the pattern, so its proof test can show the problem the pattern solves (for example `NaiveReserveStock`, which oversells). It lives only in the demo's test project, in a `Naive/` folder, and its type names start with `Naive`.
_Avoid_: Bad version, before version, anti-pattern, without-pattern code

**Pattern note**:
The short interview-rehearsal document for one pattern (`docs/patterns/NN-name.md`).
_Avoid_: Write-up, article

**Prerequisites note**:
The one document covering the seven junior patterns (`docs/patterns/00-prerequisites.md`), with a short section each and no demo. Senior pattern notes link to it from their junior view.
_Avoid_: Junior note, junior pattern note

**OrderFlow**:
The made-up order-management business that every demo takes its nouns from (Order, Product, Stock, Customer, Payment). It is a shared vocabulary, not an application.
_Avoid_: OrderFlow app, the domain app

**OrderFlow area**:
One of the six parts of OrderFlow (Catalogue, Ordering, Inventory, Pricing & shipping, Payments, Notifications) that a demo takes its scenario from. A way of grouping the shared vocabulary, not a module or a deployable part.
_Avoid_: Module, bounded context, service
