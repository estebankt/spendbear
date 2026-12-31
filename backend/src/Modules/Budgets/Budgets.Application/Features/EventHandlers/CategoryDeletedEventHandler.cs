using Budgets.Application.Abstractions;
using Budgets.Application.Services;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;
using Spending.Domain.Events;

namespace Budgets.Application.Features.EventHandlers;

/// <summary>Moves budgets, earlier periods included, to the category that took over the transactions.</summary>
public sealed class CategoryDeletedEventHandler : IEventHandler<CategoryDeletedEvent>
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly IBudgetsUnitOfWork _unitOfWork;

    public CategoryDeletedEventHandler(
        IBudgetRepository budgetRepository,
        BudgetSpendingCalculator calculator,
        IBudgetsUnitOfWork unitOfWork)
    {
        _budgetRepository = budgetRepository;
        _calculator = calculator;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(CategoryDeletedEvent @event, CancellationToken cancellationToken = default)
    {
        var budgets = await _budgetRepository.GetByUserIdAsync(@event.UserId, cancellationToken);

        foreach (var budget in budgets.Where(b => b.CategoryId == @event.CategoryId))
        {
            budget.MoveToCategory(@event.ReplacementId);
            await _calculator.RecalculateAsync(budget, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
