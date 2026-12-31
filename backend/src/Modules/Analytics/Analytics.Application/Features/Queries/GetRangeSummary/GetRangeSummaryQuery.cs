namespace Analytics.Application.Features.Queries.GetRangeSummary;

/// <summary>Both days are included.</summary>
public record GetRangeSummaryQuery(Guid UserId, DateOnly From, DateOnly To);
