namespace SpecificationPattern;

// A catalogue product, reduced to what the "available to order" rule and the queries read.
public sealed record Product(string Name, string Category, bool IsActive, int StockOnHand);
