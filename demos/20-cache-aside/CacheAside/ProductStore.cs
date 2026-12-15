namespace CacheAside;

// Stands in for the catalogue database. It counts reads, because a read is what the cache is meant to save.
public class ProductStore
{
    private readonly Dictionary<int, Product> _productsById = [];

    public int Reads { get; private set; }

    public void Add(Product product) => _productsById.Add(product.Id, product);

    public Product Get(int id)
    {
        Reads++;
        return _productsById[id];
    }

    public void SetPrice(int id, decimal price) => _productsById[id] = _productsById[id] with { Price = price };
}
