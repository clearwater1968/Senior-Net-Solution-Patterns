namespace DecoratorEfCore;

// The same contract as in the in-memory example, made async: the price now comes from a database,
// and a request should not block a thread while it waits for one.
public interface IProductCatalogue
{
    Task<decimal> GetPrice(string sku, CancellationToken ct = default);
}
