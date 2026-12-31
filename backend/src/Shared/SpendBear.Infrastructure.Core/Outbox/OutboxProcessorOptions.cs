namespace SpendBear.Infrastructure.Core.Outbox;

public class OutboxProcessorOptions
{
    public int PollingIntervalMs { get; set; } = 1000;
    public int BatchSize { get; set; } = 50;
    public int MaxRetryCount { get; set; } = 10;

    /// <summary>Wait after the first failure. It doubles after each one, up to an hour.</summary>
    public int RetryBaseDelayMs { get; set; } = 5000;

    public int RetentionDays { get; set; } = 7;
}
