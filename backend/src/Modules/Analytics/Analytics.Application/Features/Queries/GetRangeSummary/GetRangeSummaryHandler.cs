using Analytics.Application.DTOs;
using Analytics.Application.Services;
using SpendBear.SharedKernel;

namespace Analytics.Application.Features.Queries.GetRangeSummary;

/// <summary>
/// Adds up the transactions themselves: the stored snapshots are per month, so they can't answer
/// for any other range.
/// </summary>
public sealed class GetRangeSummaryHandler
{
    private const int MaxYears = 10;
    private const int EarliestYear = 2000;
    private const int LatestYear = 2100;

    private readonly ITransactionReadService _transactions;

    public GetRangeSummaryHandler(ITransactionReadService transactions)
    {
        _transactions = transactions;
    }

    public async Task<Result<RangeSummaryDto>> Handle(GetRangeSummaryQuery query, CancellationToken cancellationToken)
    {
        if (query.From.Year < EarliestYear || query.To.Year > LatestYear)
            return Invalid($"Choose days between {EarliestYear} and {LatestYear}.");
        if (query.To < query.From)
            return Invalid("The last day is before the first.");
        if (query.To >= query.From.AddYears(MaxYears))
            return Invalid($"Choose at most {MaxYears} years.");

        var before = ComparisonPeriod.Before(query.From, query.To);
        var current = await _transactions.GetDailyTotalsAsync(query.UserId, query.From, query.To, cancellationToken);
        var previous = await _transactions.GetDailyTotalsAsync(query.UserId, before.From, before.To, cancellationToken);

        var dailySpending = current
            .Where(t => !t.IsIncome)
            .GroupBy(t => t.Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailySpendingDto(g.Key, g.Sum(t => t.Total)))
            .ToList();

        return Result.Success(new RangeSummaryDto(
            Totals(query.From, query.To, current),
            Totals(before.From, before.To, previous),
            dailySpending));
    }

    private static PeriodTotalsDto Totals(DateOnly from, DateOnly to, List<DailyCategoryTotal> totals) => new(
        from,
        to,
        totals.Where(t => t.IsIncome).Sum(t => t.Total),
        totals.Where(t => !t.IsIncome).Sum(t => t.Total),
        totals.Where(t => !t.IsIncome).GroupBy(t => t.CategoryId).ToDictionary(g => g.Key, g => g.Sum(t => t.Total)));

    private static Result<RangeSummaryDto> Invalid(string message)
        => Result.Failure<RangeSummaryDto>(new Error("Analytics.InvalidRange", message));
}
