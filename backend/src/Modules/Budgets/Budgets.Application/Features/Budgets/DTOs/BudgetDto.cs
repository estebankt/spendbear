using Budgets.Domain.Entities;
using Budgets.Domain.Enums;

namespace Budgets.Application.Features.Budgets.DTOs;

public sealed record BudgetDto(
    Guid Id,
    Guid SeriesId,
    string Name,
    decimal Amount,
    string Currency,
    BudgetPeriod Period,
    DateTime StartDate,
    DateTime EndDate,
    Guid? CategoryId,
    decimal CurrentSpent,
    decimal RemainingAmount,
    decimal PercentageUsed,
    decimal WarningThreshold,
    IReadOnlyList<decimal> AlertLevels,
    bool IsPaused,
    bool HasEnded,
    bool IsExceeded,
    bool WarningTriggered
)
{
    public static BudgetDto FromEntity(Budget budget, DateTime now)
    {
        return new BudgetDto(
            budget.Id,
            budget.SeriesId,
            budget.Name,
            budget.Amount,
            budget.Currency,
            budget.Period,
            budget.StartDate,
            budget.EndDate,
            budget.CategoryId,
            budget.CurrentSpent,
            budget.RemainingAmount,
            budget.PercentageUsed,
            budget.WarningThreshold,
            budget.AlertLevels,
            budget.IsPaused,
            budget.HasEnded(now),
            budget.IsExceeded,
            budget.WarningTriggered
        );
    }
}
