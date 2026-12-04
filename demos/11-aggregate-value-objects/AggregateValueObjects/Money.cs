namespace AggregateValueObjects;

// An amount always travels with its currency, so 10 EUR and 10 USD are never added up by mistake.
public readonly record struct Money
{
    public Money(decimal amount, string currency)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public string Currency { get; }

    public static Money operator +(Money left, Money right) =>
        left.Currency == right.Currency
            ? new Money(left.Amount + right.Amount, left.Currency)
            : throw new InvalidOperationException($"Can't add {right.Currency} to {left.Currency}.");

    public static Money operator *(Money price, Quantity quantity) =>
        new(price.Amount * quantity.Value, price.Currency);

    public override string ToString() => $"{Amount} {Currency}";
}
