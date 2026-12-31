using Analytics.Application.Abstractions;
using Analytics.Application.Services;
using SpendBear.SharedKernel;
using Spending.Domain.Events;

namespace Analytics.Application.Features.EventHandlers;

/// <summary>
/// Keeps the monthly totals up to date when a transaction is created, edited or deleted.
/// </summary>
public sealed class TransactionChangedEventHandler :
    IEventHandler<TransactionCreatedEvent>,
    IEventHandler<TransactionUpdatedEvent>,
    IEventHandler<TransactionDeletedEvent>
{
    private readonly MonthlySnapshotCalculator _calculator;
    private readonly IAnalyticsUnitOfWork _unitOfWork;

    public TransactionChangedEventHandler(MonthlySnapshotCalculator calculator, IAnalyticsUnitOfWork unitOfWork)
    {
        _calculator = calculator;
        _unitOfWork = unitOfWork;
    }

    public Task Handle(TransactionCreatedEvent @event, CancellationToken cancellationToken = default)
        => RecalculateAsync(@event.UserId, [@event.Date], cancellationToken);

    public Task Handle(TransactionUpdatedEvent @event, CancellationToken cancellationToken = default)
        => RecalculateAsync(@event.UserId, [@event.OldDate, @event.Date], cancellationToken);

    public Task Handle(TransactionDeletedEvent @event, CancellationToken cancellationToken = default)
        => RecalculateAsync(@event.UserId, [@event.Date], cancellationToken);

    private async Task RecalculateAsync(Guid userId, DateTime[] dates, CancellationToken cancellationToken)
    {
        foreach (var month in dates.Select(d => new DateOnly(d.Year, d.Month, 1)).Distinct())
            await _calculator.RecalculateMonthAsync(userId, month, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
