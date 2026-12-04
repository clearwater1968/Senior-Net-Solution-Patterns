namespace SpecificationPattern;

// The catalogue page for a category: the products a customer can order, and the count in its heading.
// Neither query knows what "available to order" means; both ask the specification.
public static class CatalogueQueries
{
    private static readonly AvailableToOrderSpecification AvailableToOrder = new();

    public static IReadOnlyList<Product> Listing(IQueryable<Product> products, string category) =>
        products
            .Where(p => p.Category == category)
            .Where(AvailableToOrder)
            .OrderBy(p => p.Name)
            .ToList();

    public static int CountInCategory(IQueryable<Product> products, string category) =>
        products
            .Where(p => p.Category == category)
            .Where(AvailableToOrder)
            .Count();
}
