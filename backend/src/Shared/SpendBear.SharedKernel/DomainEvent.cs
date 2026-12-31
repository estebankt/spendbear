namespace SpendBear.SharedKernel;

/// <summary>
/// Base class for all domain events.
/// Domain events capture the occurrence of something meaningful in the domain.
/// </summary>
public abstract record DomainEvent : IDomainEvent
{
    /// <summary>
    /// Unique identifier for this event instance. It stays the same when the event is stored and
    /// loaded again, so handlers can tell a repeated event from a new one.
    /// </summary>
    public Guid EventId { get; init; }

    /// <summary>
    /// When the event occurred (UTC).
    /// </summary>
    public DateTime OccurredOn { get; init; }

    protected DomainEvent()
    {
        EventId = Guid.NewGuid();
        OccurredOn = DateTime.UtcNow;
    }

    protected DomainEvent(Guid eventId, DateTime occurredOn)
    {
        EventId = eventId;
        OccurredOn = occurredOn;
    }
}
