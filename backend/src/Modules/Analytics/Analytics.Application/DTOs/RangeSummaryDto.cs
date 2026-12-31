namespace Analytics.Application.DTOs;

/// <summary>Totals between two days, both included.</summary>
public record PeriodTotalsDto(
    DateOnly From,
    DateOnly To,
    decimal TotalIncome,
    decimal TotalExpense,
    Dictionary<Guid, decimal> SpendingByCategory);

public record DailySpendingDto(DateOnly Date, decimal Amount);

/// <param name="Previous">The period to compare with. See ComparisonPeriod.</param>
/// <param name="DailySpending">Only days with spending, oldest first.</param>
public record RangeSummaryDto(
    PeriodTotalsDto Current,
    PeriodTotalsDto Previous,
    List<DailySpendingDto> DailySpending);
