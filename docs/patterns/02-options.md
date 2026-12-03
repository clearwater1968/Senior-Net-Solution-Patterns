# 02 · Options pattern

**Category:** Composition and configuration · **Demo:** [`demos/02-options/`](../../demos/02-options/) · **Guide:** [Configuration & wiring](../../PATTERN-GUIDE.md#configuration--wiring)

## In one sentence
Settings are bound from configuration into a typed class that classes receive as `IOptions<T>`, and validated with `ValidateOnStart()` so a missing or invalid value stops the app at startup instead of failing the first request.

## The problem
`ShippingCalculator.Quote` reads `ShippingOptions.FreeShippingThreshold`. One environment forgets to set it. The binding has `.Validate(...)`, so the team thinks it is covered, but options are built lazily: nothing reads them at startup, health checks pass, and the deployment goes green. The first customer who asks for a shipping quote gets an `OptionsValidationException` (a 500 in an API). Worse, without any validation the missing value binds to `0` and every order ships free, silently.

## How it looks in .NET
- `services.AddOptions<T>().Bind(section)` binds a section; `IOptions<T>` gives one value for the app's lifetime.
- `.Validate(predicate, message)` adds a rule; `ValidateDataAnnotations()` (extra package) uses attributes instead. Validation runs when `.Value` is first read.
- `.ValidateOnStart()` registers a startup check: the host validates the options in `StartAsync` and throws `OptionsValidationException`.
- In the demo: `ShippingRegistration.AddShipping` holds the `// PATTERN:` line; the naive registration without it is in `OptionsPattern.Tests/Naive/`.

```csharp
services.AddOptions<ShippingOptions>()
    .Bind(configuration.GetSection("Shipping"))
    .Validate(o => o.FreeShippingThreshold > 0, "Shipping:FreeShippingThreshold must be greater than 0.")
    .Validate(o => o.FlatRate >= 0, "Shipping:FlatRate must be 0 or more.")
    .ValidateOnStart();   // fail in StartAsync, not on the first Quote

public sealed class ShippingCalculator(IOptions<ShippingOptions> options) { /* options.Value */ }
```

## Trade-offs
- Startup fails hard: one bad setting takes the whole app down, even if only one feature uses it. That is the point, but it needs a deployment that rolls back on a failed start.
- `ValidateOnStart` only works where a host starts. A console tool or test that builds a bare `ServiceProvider` never runs it.
- `IOptions<T>` never reloads. `IOptionsSnapshot<T>` (scoped, re-read per request) and `IOptionsMonitor<T>` (singleton, with change notifications) do, at the cost of re-validating on each change and of code that must cope with values changing mid-flight.
- Delegate rules keep validation in code; DataAnnotations read nicer on the class but add a package and are reflection-based. For larger rule sets, implement `IValidateOptions<T>`, or use the source-generated `[OptionsValidator]` (.NET 8+).

## When NOT to use it
- A value that never changes per environment is a constant, not a setting.
- A value that changes per request or per customer belongs in the database or the request, not in options.
- Secrets still come through options, but from user secrets or a vault provider, never from a committed `appsettings.json`.

## Junior vs senior vs architect view
- **Junior:** reads `configuration["Shipping:FlatRate"]` with string keys wherever it is needed, and finds a typo in Production.
- **Senior:** binds a typed options class per feature, validates it, and adds `ValidateOnStart` so the deployment proves the config.
- **Architect:** treats configuration as a contract per environment: each module owns its section, required values fail the release pipeline, and reloadable settings are chosen on purpose.

## Interview questions
1. **`IOptions<T>` vs `IOptionsSnapshot<T>` vs `IOptionsMonitor<T>`?** `IOptions` is a singleton read once. `IOptionsSnapshot` is scoped and re-reads per request, so it can't go into a singleton. `IOptionsMonitor` is a singleton with `CurrentValue` and `OnChange`, for singletons that need reloads.
2. **When does options validation run?** On the first read of `.Value` (or `Get`), unless `ValidateOnStart()` is added, which runs it during host startup.
3. **What happens if a key is missing and nothing validates it?** The property keeps its default (`0`, `null`), and the app quietly runs with that value.
4. **How do you validate options?** `.Validate(...)` delegates, `ValidateDataAnnotations()`, an `IValidateOptions<T>` class, or the `[OptionsValidator]` source generator.

## Proof in this repo
`ProofTests.Without_ValidateOnStart_bad_config_fails_on_first_quote` builds a host with `Shipping:FreeShippingThreshold` missing and the naive registration: `StartAsync` succeeds, and the first `Quote` throws `OptionsValidationException`. `ProofTests.With_ValidateOnStart_bad_config_stops_startup` builds the same host with `AddShipping`: `StartAsync` itself throws `OptionsValidationException`, before any quote.

## Learn more
- [MS Docs: Options pattern](https://learn.microsoft.com/dotnet/core/extensions/options)
- [MS Docs: Options validation](https://learn.microsoft.com/dotnet/core/extensions/options#options-validation)
- [codewithmukesh: IOptions vs Snapshot vs Monitor](https://codewithmukesh.com/blog/options-pattern-in-aspnet-core/)
