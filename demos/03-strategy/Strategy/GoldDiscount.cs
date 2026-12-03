namespace Strategy;

// Gold customers get 10% off the subtotal.
public class GoldDiscount : IDiscountStrategy
{
    public string CustomerType => "Gold";

    public decimal Apply(decimal subtotal) => subtotal * 0.90m;
}
