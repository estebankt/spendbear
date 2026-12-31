namespace SpendBear.Infrastructure.Core.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredOn { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public int RetryCount { get; set; }

    /// <summary>When a failed event may be tried again. Null = right away.</summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>When the processor gave up on the event. Null = it hasn't.</summary>
    public DateTime? FailedAt { get; set; }

    public string? LastError { get; set; }
    public string SourceModule { get; set; } = string.Empty;
}
