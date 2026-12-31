using Budgets.Application.Services;
using Budgets.Application.Abstractions;
using Budgets.Application.Features.Budgets.DTOs;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.UpdateBudget;

public sealed class UpdateBudgetHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly ICategoryAccessService _categoryAccess;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly BudgetRenewer _renewer;
    private readonly IBudgetsUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public UpdateBudgetHandler(
        IBudgetRepository budgetRepository,
        ICategoryAccessService categoryAccess,
        BudgetSpendingCalculator calculator,
        BudgetRenewer renewer,
        IBudgetsUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _categoryAccess = categoryAccess;
        _calculator = calculator;
        _renewer = renewer;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public Task<Result<BudgetDto>> Handle(
        UpdateBudgetCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
        => _unitOfWork.RetryOnConflictAsync(() => HandleOnceAsync(command, userId, cancellationToken));

    private async Task<Result<BudgetDto>> HandleOnceAsync(
        UpdateBudgetCommand command,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var budget = await _budgetRepository.GetByIdAsync(command.Id, cancellationToken);
        if (budget is null)
            return Result.Failure<BudgetDto>(new Error("Budget.NotFound", "Budget not found"));

        if (budget.UserId != userId)
            return Result.Failure<BudgetDto>(new Error("Budget.Unauthorized", "You can only update your own budgets"));

        if (command.CategoryId is { } categoryId
            && categoryId != budget.CategoryId
            && !await _categoryAccess.CanUseAsync(userId, categoryId, cancellationToken))
            return Result.Failure<BudgetDto>(CategoryErrors.NotAvailable);

        // Before the change: an earlier start date can put the current period in the past
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var wasOver = budget.HasEnded(now);

        var updateResult = budget.Update(
            command.Name,
            command.Amount,
            command.Period,
            command.StartDate ?? budget.StartDate,
            command.CategoryId,
            command.AlertLevels ?? [command.WarningThreshold]
        );
        if (updateResult.IsFailure)
            return Result.Failure<BudgetDto>(updateResult.Error);

        await _calculator.RecalculateAsync(budget, cancellationToken);

        // The next period may exist already, with the old settings. Remove it, and it is
        // created again from this one. Editing a period that is over changes only that period.
        if (!wasOver)
        {
            foreach (var later in await _budgetRepository.GetLaterPeriodsAsync(budget, cancellationToken))
                await _budgetRepository.DeleteAsync(later, cancellationToken);

            budget.MarkAsLatestPeriod();
            await _renewer.RenewUpToTodayAsync(budget, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(BudgetDto.FromEntity(budget, now));
    }
}
