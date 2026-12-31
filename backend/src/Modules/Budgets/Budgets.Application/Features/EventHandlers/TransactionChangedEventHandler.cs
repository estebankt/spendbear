using Budgets.Application.Abstractions;
using Budgets.Application.Services;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;
using Spending.Domain.Entities;
using Spending.Domain.Events;

namespace Budgets.Application.Features.EventHandlers;

/// <summary>
/// Keeps budgets up to date when a transaction is created, edited or deleted.
/// </summary>
public sealed class TransactionChangedEventHandler :
    IEventHandler<TransactionCreatedEvent>,
    IEventHandler<TransactionUpdatedEvent>,
    IEventHandler<TransactionDeletedEvent>
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly IBudgetsUnitOfWork _unitOfWork;

    public TransactionChangedEventHandler(
        IBudgetRepository budgetRepository,
        BudgetSpendingCalculator calculator,
        IBudgetsUnitOfWork unitOfWork)
    {
        _budgetRepository = budgetRepository;
        _calculator = calculator;
        _unitOfWork = unitOfWork;
    }

    public Task Handle(TransactionCreatedEvent @event, CancellationToken cancellationToken = default)
    {
        return @event.Type == TransactionType.Expense
            ? RecalculateAsync(@event.UserId, [@event.Date], cancellationToken)
            : Task.CompletedTask;
    }

    public Task Handle(TransactionUpdatedEvent @event, CancellationToken cancellationToken = default)
    {
        return @event.Type == TransactionType.Expense || @event.OldType == TransactionType.Expense
            ? RecalculateAsync(@event.UserId, [@event.OldDate, @event.Date], cancellationToken)
            : Task.CompletedTask;
    }

    public Task Handle(TransactionDeletedEvent @event, CancellationToken cancellationToken = default)
    {
        return @event.Type == TransactionType.Expense
            ? RecalculateAsync(@event.UserId, [@event.Date], cancellationToken)
            : Task.CompletedTask;
    }

    private async Task RecalculateAsync(Guid userId, DateTime[] dates, CancellationToken cancellationToken)
    {
        var recalculated = new HashSet<Guid>();

        foreach (var date in dates.Distinct())
        {
            var budgets = await _budgetRepository.GetActiveBudgetsForUserAsync(userId, date, cancellationToken);

            foreach (var budget in budgets.Where(b => recalculated.Add(b.Id)))
                await _calculator.RecalculateAsync(budget, cancellationToken);
        }

        if (recalculated.Count > 0)
            await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
