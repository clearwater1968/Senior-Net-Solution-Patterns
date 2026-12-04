namespace SpecificationPattern.Tests.Naive;

// The obvious way: each query writes the "available to order" rule inline. The listing came
// first and has the full rule; the count was written later, from memory, and checks only IsActive.
// Nothing fails to compile and each query looks right on its own; they just stop agreeing.
public static class NaiveCatalogueQueries
{
    public static IReadOnlyList<Product> Listing(IQueryable<Product> products, string category) =>
        products
            .Where(p => p.Category == category)
            .Where(p => p.IsActive && p.StockOnHand > 0)
            .OrderBy(p => p.Name)
            .ToList();

    public static int CountInCategory(IQueryable<Product> products, string category) =>
        products
            .Where(p => p.Category == category)
            .Where(p => p.IsActive)
            .Count();
}
