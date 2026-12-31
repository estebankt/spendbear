namespace SpendBear.SharedKernel;

/// <summary>Only US dollars for now: totals add amounts up, and we don't convert currencies.</summary>
public static class Currencies
{
    public const string Supported = "USD";

    public static readonly Error NotSupported = new("Currency.NotSupported", "SpendBear only supports US dollars (USD) for now.");
}
