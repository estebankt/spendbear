using Budgets.Application.Abstractions;
using Budgets.Application.Services;
using Budgets.Domain.Events;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.RecalculateBudget;

/// <summary>
/// Works out one budget's spending again. It also runs after a budget is created, to count
/// a transaction that was saved while the budget was still being created.
/// </summary>
public sealed class RecalculateBudgetHandler : IEventHandler<BudgetCreatedEvent>
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly IBudgetsUnitOfWork _unitOfWork;

    public RecalculateBudgetHandler(
        IBudgetRepository budgetRepository,
        BudgetSpendingCalculator calculator,
        IBudgetsUnitOfWork unitOfWork)
    {
        _budgetRepository = budgetRepository;
        _calculator = calculator;
        _unitOfWork = unitOfWork;
    }

    public Task Handle(BudgetCreatedEvent @event, CancellationToken cancellationToken = default)
        => Handle(@event.BudgetId, cancellationToken);

    public async Task Handle(Guid budgetId, CancellationToken cancellationToken = default)
    {
        var budget = await _budgetRepository.GetByIdAsync(budgetId, cancellationToken);
        if (budget is null)
            return; // Deleted since

        await _calculator.RecalculateAsync(budget, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
