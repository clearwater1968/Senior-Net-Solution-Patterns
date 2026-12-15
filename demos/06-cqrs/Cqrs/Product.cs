namespace Cqrs;

// The write model: a product that guards its own price. Commands load it, change it through a method and save it.
public sealed class Product(Guid id, string name, decimal price, string description)
{
    public Guid Id { get; private set; } = id;

    public string Name { get; private set; } = name;

    public decimal Price { get; private set; } = price;

    // The long marketing text for the product page. The catalogue list never shows it, so its read never needs it.
    public string Description { get; private set; } = description;

    public void ChangePrice(decimal newPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(newPrice);
        Price = newPrice;
    }
}
