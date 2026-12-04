// Copied from demos/11-aggregate-value-objects.
namespace RepositoryVsDbContext;

// A value object instead of a raw int: "how many" is always a positive whole number.
public readonly record struct Quantity
{
    public Quantity(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    public int Value { get; }

    public override string ToString() => Value.ToString();
}
