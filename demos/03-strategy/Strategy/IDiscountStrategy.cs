namespace Strategy;

// One discount rule per customer type. CustomerType is a string, not an enum,
// so a new type is a new class and nothing else: no shared enum to edit.
public interface IDiscountStrategy
{
    string CustomerType { get; }

    decimal Apply(decimal subtotal);
}
