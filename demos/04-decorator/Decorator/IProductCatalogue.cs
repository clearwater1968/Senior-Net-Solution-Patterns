namespace Decorator;

// Looks up a product's current price. Orders price the same few products again and again,
// so this is the call worth wrapping when the source behind it is slow.
public interface IProductCatalogue
{
    decimal GetPrice(string sku);
}
