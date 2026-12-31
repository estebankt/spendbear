using Budgets.Application.Services;
using Budgets.Application.Abstractions;
using Budgets.Application.Features.Budgets.DTOs;
using Budgets.Domain.Entities;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.CreateBudget;

public sealed class CreateBudgetHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly ICategoryAccessService _categoryAccess;
    private readonly BudgetSpendingCalculator _calculator;
    private readonly BudgetRenewer _renewer;
    private readonly IBudgetsUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CreateBudgetHandler(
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

    public async Task<Result<BudgetDto>> Handle(
        CreateBudgetCommand command,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var budgetResult = Budget.Create(
            command.Name,
            command.Amount,
            command.Currency,
            command.Period,
            command.StartDate,
            userId,
            command.CategoryId,
            command.AlertLevels ?? [command.WarningThreshold]
        );

        if (budgetResult.IsFailure)
            return Result.Failure<BudgetDto>(budgetResult.Error);

        if (command.CategoryId is { } categoryId
            && !await _categoryAccess.CanUseAsync(userId, categoryId, cancellationToken))
            return Result.Failure<BudgetDto>(CategoryErrors.NotAvailable);

        // Count what was already spent in this period
        await _calculator.RecalculateAsync(budgetResult.Value, cancellationToken);

        await _budgetRepository.AddAsync(budgetResult.Value, cancellationToken);
        await _renewer.RenewUpToTodayAsync(budgetResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(BudgetDto.FromEntity(budgetResult.Value, _timeProvider.GetUtcNow().UtcDateTime));
    }
}
