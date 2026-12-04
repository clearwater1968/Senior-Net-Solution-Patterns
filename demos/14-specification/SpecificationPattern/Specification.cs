using System.Linq.Expressions;

namespace SpecificationPattern;

// One business rule as an object. The rule is an Expression, not a Func, so a query provider
// such as EF Core can translate it to SQL; IsSatisfiedBy runs the same rule in memory.
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    public abstract Expression<Func<T, bool>> ToExpression();

    // Compiling an expression tree is costly, so it happens once per specification instance.
    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);
}

public static class SpecificationExtensions
{
    // Lets a query read products.Where(new AvailableToOrderSpecification()). Passing the
    // expression keeps it IQueryable, so the filter runs in the data source, not after loading.
    public static IQueryable<T> Where<T>(this IQueryable<T> source, Specification<T> specification) =>
        Queryable.Where(source, specification.ToExpression());
}
