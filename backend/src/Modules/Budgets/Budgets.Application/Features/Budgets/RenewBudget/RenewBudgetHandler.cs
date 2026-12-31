using Budgets.Application.Abstractions;
using Budgets.Application.Services;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.RenewBudget;

/// <summary>
/// Creates the next period of a budget. The one that ended stays as history.
/// </summary>
public sealed class RenewBudgetHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly IBudgetsUnitOfWork _unitOfWork;

    public RenewBudgetHandler(
        IBudgetRepository budgetRepository,
        BudgetSpendingCalculator calculator,
        IBudgetsUnitOfWork unitOfWork)
    {
        _budgetRepository = budgetRepository;
        _calculator = calculator;
        _unitOfWork = unitOfWork;
    }

    public Task<Result> Handle(Guid budgetId, CancellationToken cancellationToken = default)
        => _unitOfWork.RetryOnConflictAsync(() => HandleOnceAsync(budgetId, cancellationToken));

    private async Task<Result> HandleOnceAsync(Guid budgetId, CancellationToken cancellationToken)
    {
        var budget = await _budgetRepository.GetByIdAsync(budgetId, cancellationToken);
        if (budget is null)
            return Result.Failure(new Error("Budget.NotFound", "Budget not found"));

        var renewal = budget.Renew();
        if (renewal.IsFailure)
            return renewal;

        await _calculator.RecalculateAsync(renewal.Value, cancellationToken);
        await _budgetRepository.AddAsync(renewal.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
