namespace SpendBear.SharedKernel;

public static class Amounts
{
    /// <summary>The most one transaction or budget can be. Far below what the database can store, so totals fit too.</summary>
    public const decimal Max = 999_999_999.99m;

    public static readonly Error TooLarge = new("Amount.TooLarge", "The amount can be at most $999,999,999.99.");
}
