namespace DecoratorEfCore;

public sealed class Product(string sku, decimal price)
{
    public string Sku { get; private set; } = sku;

    public decimal Price { get; private set; } = price;
}
