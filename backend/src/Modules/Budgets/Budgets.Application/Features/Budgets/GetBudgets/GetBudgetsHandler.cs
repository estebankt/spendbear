using Budgets.Application.Features.Budgets.DTOs;
using Budgets.Domain.Entities;
using Budgets.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Budgets.Application.Features.Budgets.GetBudgets;

public sealed class GetBudgetsHandler
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly TimeProvider _timeProvider;

    public GetBudgetsHandler(IBudgetRepository budgetRepository, TimeProvider timeProvider)
    {
        _budgetRepository = budgetRepository;
        _timeProvider = timeProvider;
    }

    public async Task<Result<List<BudgetDto>>> Handle(
        GetBudgetsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        List<Budget> budgets;
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        if (query.From is not null || query.To is not null)
        {
            if (query.From is not { } from || query.To is not { } to || from > to)
                return Result.Failure<List<BudgetDto>>(
                    new Error("GetBudgets.InvalidRange", "Give both days, the first one not after the last"));

            budgets = await _budgetRepository.GetBudgetsInRangeAsync(
                userId,
                from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc),
                query.CategoryId,
                cancellationToken);
        }
        else if (query.ActiveOnly)
        {
            var date = query.Date ?? now;

            if (query.CategoryId.HasValue)
            {
                budgets = await _budgetRepository.GetBudgetsByCategoryAsync(
                    userId,
                    query.CategoryId.Value,
                    date,
                    cancellationToken);
            }
            else
            {
                budgets = await _budgetRepository.GetActiveBudgetsForUserAsync(
                    userId,
                    date,
                    cancellationToken);
            }
        }
        else
        {
            budgets = await _budgetRepository.GetByUserIdAsync(userId, cancellationToken);
        }

        var dtos = budgets.Select(budget => BudgetDto.FromEntity(budget, now)).ToList();
        return Result.Success(dtos);
    }
}
