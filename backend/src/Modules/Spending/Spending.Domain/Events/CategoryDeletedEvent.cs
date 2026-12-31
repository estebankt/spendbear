using SpendBear.SharedKernel;

namespace Spending.Domain.Events;

/// <param name="ReplacementId">The category that takes over whatever used this one.</param>
public sealed record CategoryDeletedEvent(
    Guid CategoryId,
    Guid UserId,
    Guid ReplacementId
) : DomainEvent();
