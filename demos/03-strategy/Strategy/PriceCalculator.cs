namespace Strategy;

// Prices an order subtotal for a customer type. It knows no customer types itself:
// it receives every registered IDiscountStrategy and picks the one that matches.
public class PriceCalculator
{
    private readonly Dictionary<string, IDiscountStrategy> _strategiesByCustomerType;

    public PriceCalculator(IEnumerable<IDiscountStrategy> strategies)
    {
        // Two rules for one customer type is a wiring mistake: ToDictionary throws at startup
        // instead of letting registration order decide which discount wins.
        _strategiesByCustomerType = strategies.ToDictionary(s => s.CustomerType);
    }

    public decimal Price(string customerType, decimal subtotal)
    {
        // PATTERN: the rule is looked up, not switched on, so a new customer type is one more registered class and this method never changes.
        if (!_strategiesByCustomerType.TryGetValue(customerType, out var strategy))
        {
            // No silent default: an unknown type fails loudly rather than paying full price unnoticed.
            throw new InvalidOperationException($"No discount strategy is registered for customer type '{customerType}'.");
        }

        return strategy.Apply(subtotal);
    }
}
