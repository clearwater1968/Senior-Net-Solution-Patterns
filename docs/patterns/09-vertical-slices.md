# 09 · Vertical slices

**Category:** Application flow and structure · **Demo:** [`demos/09-vertical-slices/`](../../demos/09-vertical-slices/) · **Guide:** [Request flow & errors](../../PATTERN-GUIDE.md#request-flow--errors)

## In one sentence
Organise code by feature, so one folder holds a use case's endpoint, request and handler, and keep slices from referencing each other, so a change to one feature cannot break another.

## The problem
OrderFlow's Ordering API is laid out by layer: `Controllers/`, `Services/OrderService.cs`, `Repositories/`. Placing and cancelling an order share the service and its request types, so a refund rule for cancelling touches four folders, and a new required field added for placing an order quietly breaks cancelling. Moving to feature folders helps until the coupling creeps back: the cancel handler reuses `PlaceOrderRequest` because it is public and already has the customer and total. It compiles, every test passes, and the slices are no longer apart.

## How it looks in .NET
**The rule in this demo:** a slice is a namespace under `VerticalSlices.Features` (`PlaceOrder`, `CancelOrder`), and it references **no other slice at all, public types included**, not just its "internals". What both need (`Order`, `OrderStore`) lives outside the features in `VerticalSlices.Orders`, the only code slices may share; `Program.cs` is outside too and wires every slice. Why a test: every slice is in one assembly, and [`internal`](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/internal) means "visible in the same assembly", so the compiler cannot keep slices apart. `ProofTests` enforces the rule, and its failure message says how to fix a break.

- `Features/PlaceOrder/` and `Features/CancelOrder/` each hold a request record, a handler class and an endpoint (`MapPlaceOrder`, `MapCancelOrder`) that maps a [Minimal API](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis) route and calls its own handler directly, with no dispatcher.
- The rule is one [NetArchTest.eNhancedEdition](https://github.com/NeVeSpl/NetArchTest.eNhancedEdition) chain in `ProofTests`; its `// PATTERN:` comment says why public types count.
- `CancelOrderRequest` holds the main project's `// PATTERN:` comment: the slice keeps its own request type rather than reuse the public `PlaceOrderRequest`.

```csharp
private static TestResult CheckNoDependenciesBetweenSlices(Assembly assembly, string featuresNamespace)
{
    var result = Types.InAssembly(assembly)
        .Slice().ByNamespacePrefix(featuresNamespace)
        .Should().NotHaveDependenciesBetweenSlices()
        .GetResult();

    // A rule that finds no slices passes by checking nothing, for example after a typo in the namespace.
    Assert.NotEmpty(Types.InAssembly(assembly).That().ResideInNamespace(featuresNamespace).GetTypes());
    return result;
}
```

## Trade-offs
- Some duplication on purpose: `CancelOrderRequest` and `PlaceOrderRequest` may look alike, but they change for different reasons. Sharing them across slices is coupling, not reuse.
- Shared code needs a deliberate home (`VerticalSlices.Orders`). If everything drifts there, it becomes the old service layer under a new name.
- Cross-cutting concerns (validation, logging) belong to no slice: a pipeline (#7) or middleware (#10) applies them once.
- The test needs a library that reads method bodies. A hand-written reflection test sees signatures, fields and base types, but [`MethodBody`](https://learn.microsoft.com/en-us/dotnet/api/system.reflection.methodbody) gives only raw IL bytes, so a `new PlaceOrderRequest(...)` inside a method would slip through. NetArchTest.eNhancedEdition has one quiet maintainer; [ArchUnitNET](https://github.com/TNG/ArchUnitNET) is the actively maintained fallback with an equivalent slice rule (`Slices().Matching("….Features.(*)").Should().NotDependOnEachOther()`).

## When NOT to use it
- A small CRUD app with a few endpoints: feature folders are cheap, but the no-sharing rule and its test guard little.
- A rich domain whose rules many features share: those rules belong in a domain model (#11) that slices call, not copied into each slice.
- Features that must work together (cancelling undoes a stock reservation): that is a module boundary with a contract, not two slices reaching into each other.

## Junior vs senior vs architect view
- **Junior:** organises by layer: controllers, services, repositories. Grows out of [Layered (N-tier) architecture](00-prerequisites.md#layered-n-tier-architecture) and [MVC](00-prerequisites.md#mvc).
- **Senior:** organises by feature, keeps each slice self-contained, moves only truly shared code outside the features and enforces the boundary with a test.
- **Architect:** decides where slices stop and modules begin: slices inside a module, modules talking through contracts in a modular monolith.

## Interview questions
1. **Vertical slices vs Clean Architecture?** Clean Architecture splits by layer with dependencies pointing inward; slices split by feature and each takes only the structure it needs. They combine: slices on the outside, a domain core where the rules are rich.
2. **Isn't the duplication between slices a smell?** Only if the code changes for the same reason. Two look-alike request types for different features should stay apart.
3. **How do you stop slices depending on each other?** Not with `internal`, because the slices share an assembly. An architecture test in CI, or one project per slice, which is usually too heavy.
4. **Where do validation and logging go?** In a pipeline around every handler (#7) or in middleware (#10), so no slice repeats them.

## Proof in this repo
`ProofTests.Without_slice_boundaries_cancel_order_depends_on_place_order` runs the slices rule on the naive types in `Naive/`, where `NaiveCancelOrderHandler` takes the place-order slice's `NaivePlaceOrderRequest`: the rule fails and names that handler. `ProofTests.With_slice_boundaries_no_feature_depends_on_another` runs the same helper on the demo's assembly and passes. Because both share one helper, the rule seen failing is the rule that passes. Making `CancelOrderHandler` use a `PlaceOrder` type turns the `With_` test red with the rule and the fix in its message.

## Learn more
- [Jimmy Bogard: Vertical Slice Architecture](https://jimmybogard.com/vertical-slice-architecture/)
- [Milan Jovanović: VSA vs Clean Architecture](https://milanjovanovic.tech/blog/vertical-slice-architecture)
- [On .NET Live: Clean Architecture, Vertical Slices & Modular Monoliths](https://learn.microsoft.com/en-us/shows/on-dotnet/on-dotnet-live-clean-architecture-vertical-slices-and-modular-monoliths-oh-my)
- [NetArchTest.eNhancedEdition: Slices](https://github.com/NeVeSpl/NetArchTest.eNhancedEdition) · [ArchUnitNET](https://github.com/TNG/ArchUnitNET)
