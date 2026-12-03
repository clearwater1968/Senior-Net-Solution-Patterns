namespace Strategy;

// Regular customers pay the full subtotal. It is still a strategy, so "no discount"
// is a rule someone chose, not whatever a default branch happens to do.
public class RegularDiscount : IDiscountStrategy
{
    public string CustomerType => "Regular";

    public decimal Apply(decimal subtotal) => subtotal;
}
