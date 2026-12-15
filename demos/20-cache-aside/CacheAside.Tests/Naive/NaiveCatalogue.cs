namespace CacheAside.Tests.Naive;

// The catalogue without a cache: every product page is a trip to the database.
public class NaiveCatalogue(ProductStore store)
{
    public Product GetProduct(int id) => store.Get(id);
}
