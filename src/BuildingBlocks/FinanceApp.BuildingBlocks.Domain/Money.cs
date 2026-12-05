namespace FinanceApp.BuildingBlocks.Domain;

/// <summary>
/// A ZAR amount. Credit is positive, debit is negative. Two decimal places, midpoint away from zero.
/// </summary>
public readonly record struct Money
{
    public const string Currency = "ZAR";

    public decimal Amount { get; }

    private Money(decimal amount) => Amount = amount;

    public static Money Zero => new(0m);

    public static Money Of(decimal amount) =>
        new(decimal.Round(amount, 2, MidpointRounding.AwayFromZero));

    public override string ToString() => $"{Currency} {Amount:0.00}";
}
