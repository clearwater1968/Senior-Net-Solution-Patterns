# 00 · Prerequisites: the seven junior patterns

**Guide:** [PATTERN-GUIDE.md](../../PATTERN-GUIDE.md) · **Source list:** [Junior level](../../dotnet-senior-patterns.md#junior-level-the-prerequisites)

The patterns to be comfortable with before the senior list. Each section says what the pattern is, when to use it in .NET, an OrderFlow example, and the senior pattern it grows into. There are no demos or proof tests here: the senior demos build on these ideas.

| Junior pattern | Grows into |
|---|---|
| [Layered (N-tier) architecture](#layered-n-tier-architecture) | #9 Vertical slices |
| [MVC](#mvc) | #9 Vertical slices |
| [Factory Method](#factory-method) | #3 Strategy |
| [Builder](#builder) | No senior note: test-data builders in proof tests |
| [Singleton (and why DI replaces it)](#singleton-and-why-di-replaces-it) | #1 DI & lifetimes |
| [Observer (.NET events)](#observer-net-events) | #12 Domain events |
| [Template Method](#template-method) | #3 Strategy |

## Layered (N-tier) architecture

**What it is.** The code is split by technical role: presentation (controllers or endpoints), business logic (services) and data access. Each layer calls only the one below it.

**When to use it in .NET.** Small and medium apps, and most codebases you will join: it is the default shape of the ASP.NET Core templates and many tutorials. It stays easy to follow while each feature touches only a few files.

**OrderFlow example.** Placing an order goes `OrdersController` → `OrderService` → `OrderRepository` → database. Adding "cancel an order" means touching a file in every layer, and over time `OrderService` collects every order rule in one large class.

```csharp
public class OrderService(IOrderRepository orders) { /* place, cancel, refund: every order rule lands here */ }
```

**Grows into.** [#9 Vertical slices](../../dotnet-senior-patterns.md#b-application-flow-and-structure). A senior keeps the "only call down" idea but cuts by feature instead of by layer, so "cancel an order" lives in one folder.

**Learn more:** [MS Docs: Common web app architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

## MVC

**What it is.** Model-View-Controller separates the data (model), what the user sees (view) and the code that handles the request and picks a response (controller).

**When to use it in .NET.** ASP.NET Core MVC and Razor apps. Web API controllers are the same idea without views: the controller returns data instead of HTML.

**OrderFlow example.** `OrdersController.Details(id)` loads an `Order`, maps it to an `OrderViewModel` and returns a view or JSON. The controller stays thin; the order rules belong elsewhere.

```csharp
public IActionResult Details(int id) => View(new OrderViewModel(orders.Get(id)));
```

**Grows into.** [#9 Vertical slices](../../dotnet-senior-patterns.md#b-application-flow-and-structure). Controllers group actions by noun (everything about orders in one class); slices group by use case, and this repo's demos use Minimal API endpoints instead of controllers.

**Learn more:** [MS Docs: ASP.NET Core MVC overview](https://learn.microsoft.com/en-us/aspnet/core/mvc/overview)

## Factory Method

**What it is.** A method or class decides which concrete type to create, so the caller works with an interface and doesn't need to know the concrete types.

**When to use it in .NET.** When the type to create depends on input or configuration. In .NET the "factory" is often a small class or a `Func<T>` registered in DI.

**OrderFlow example.** `ShippingCalculatorFactory.Create(order.Country)` returns a `DomesticShippingCalculator` or an `InternationalShippingCalculator`. The checkout code only calls `Calculate(order)`.

```csharp
IShippingCalculator calculator = ShippingCalculatorFactory.Create(order.Country);
var shipping = calculator.Calculate(order);
```

**Grows into.** [#3 Strategy](../../dotnet-senior-patterns.md#a-composition-and-configuration). The factory picks *which* object to use; Strategy focuses on the interchangeable rules behind one interface, with each rule registered in DI so a new one needs no change to existing code.

**Learn more:** [Refactoring.Guru: Factory Method](https://refactoring.guru/design-patterns/factory-method)

## Builder

**What it is.** Builds a complex object step by step, often with a fluent API, so each call sets one part and the defaults cover the rest.

**When to use it in .NET.** Objects with many optional parts, and test data in unit tests. The framework uses it too: `WebApplication.CreateBuilder(args)` returns a builder.

**OrderFlow example.** In a test, an `OrderBuilder` creates a valid `Order` and lets the test set only the details it cares about, so the test reads as its scenario.

```csharp
var order = new OrderBuilder().ForCustomer("C-42").WithLine("P-1", quantity: 3).Build();
```

**Grows into.** No senior pattern note links here. Builder appears only as test-data builders inside proof tests, where it keeps the `Without_`/`With_` pair short and focused on the pattern being proved.

**Learn more:** [Refactoring.Guru: Builder](https://refactoring.guru/design-patterns/builder)

## Singleton (and why DI replaces it)

**What it is.** Exactly one instance for the whole application. The classic version is a class with a private constructor and a static `Instance` property.

**When to use it in .NET.** Hardly ever as a hand-written static. Register the class as a DI singleton (`AddSingleton<T>()`) instead: you still get one instance, but callers receive it through their constructor, so tests can replace it.

**OrderFlow example.** A `ProductPriceCache` read through `ProductPriceCache.Instance` hides the dependency and makes every test share one cache. Registered with `AddSingleton<ProductPriceCache>()` and injected into the services that need it, it can be swapped for a fake.

```csharp
var price = ProductPriceCache.Instance.Get("P-1");   // hidden dependency, shared by every test
builder.Services.AddSingleton<ProductPriceCache>();  // still one instance, but injected and replaceable
```

**Grows into.** [#1 DI & lifetimes](../../dotnet-senior-patterns.md#a-composition-and-configuration). A senior chooses between singleton, scoped and transient lifetimes, and spots a captive dependency: a scoped service, such as a `DbContext`, held by a singleton.

**Learn more:** [Refactoring.Guru: Singleton](https://refactoring.guru/design-patterns/singleton)

## Observer (.NET events)

**What it is.** A subject keeps a list of subscribers and notifies them when something changes. In C# this is built in: an `event` with `+=` to subscribe.

**When to use it in .NET.** UI events and in-process notifications where the subject shouldn't know who listens. Watch subscription lifetimes: a subscriber that never unsubscribes is kept alive by the subject.

**OrderFlow example.** `Order` raises `Placed`; a stock handler and an email handler subscribe. `Order` doesn't reference either of them, so adding a third listener changes nothing in `Order`.

```csharp
order.Placed += (sender, e) => stock.Reserve(e.Lines);
```

**Grows into.** [#12 Domain events](../../dotnet-senior-patterns.md#c-domain-and-data). Instead of live C# events, the aggregate records `OrderPlaced` and the handlers run when the unit of work saves, so they see a consistent state and can be tested.

**Learn more:** [Refactoring.Guru: Observer](https://refactoring.guru/design-patterns/observer)

## Template Method

**What it is.** A base class fixes the steps of an algorithm in one method, and subclasses fill in some of the steps by overriding them.

**When to use it in .NET.** Shared workflows with small variations, when the variations are few and stable. `BackgroundService.ExecuteAsync` is a framework example: the base class owns start and stop, and you fill in the work.

**OrderFlow example.** `OrderPriceCalculator.Calculate()` always sums the lines, applies a discount and adds tax; `RetailPriceCalculator` and `WholesalePriceCalculator` override only `ApplyDiscount`.

```csharp
protected virtual decimal ApplyDiscount(decimal subtotal) => subtotal;  // the one step subclasses change
```

**Grows into.** [#3 Strategy](../../dotnet-senior-patterns.md#a-composition-and-configuration). As variations grow, inheritance gets rigid: one subclass per combination. A senior moves the varying step into an injected strategy (composition over inheritance).

**Learn more:** [Refactoring.Guru: Template Method](https://refactoring.guru/design-patterns/template-method)
