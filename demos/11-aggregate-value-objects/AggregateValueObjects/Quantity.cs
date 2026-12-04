namespace AggregateValueObjects;

// A value object instead of a raw int: "how many" is always a positive whole number.
// `record` gives value equality, so new Quantity(2) == new Quantity(2).
public readonly record struct Quantity
{
    public Quantity(int value)
    {
        // PATTERN: the constructor is the only way to make a Quantity, so an invalid one can't exist.
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
        Value = value;
    }

    public int Value { get; }

    public override string ToString() => Value.ToString();
}
