using System.Linq.Expressions;

namespace SpecificationPattern;

public sealed class AvailableToOrderSpecification : Specification<Product>
{
    public override Expression<Func<Product, bool>> ToExpression() =>
        // PATTERN: the one place "available to order" is written; every query that needs it takes it from here.
        product => product.IsActive && product.StockOnHand > 0;
}
