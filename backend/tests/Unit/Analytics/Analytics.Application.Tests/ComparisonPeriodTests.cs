using System.Globalization;
using Analytics.Application.Services;
using FluentAssertions;

namespace Analytics.Application.Tests;

public class ComparisonPeriodTests
{
    [Theory]
    [InlineData("2026-12-01", "2026-12-10", "2026-11-01", "2026-11-10")] // The month so far
    [InlineData("2026-03-01", "2026-03-30", "2026-02-01", "2026-02-28")] // The month before is shorter
    [InlineData("2026-12-01", "2026-12-31", "2026-11-01", "2026-11-30")] // A whole month
    [InlineData("2026-02-01", "2026-02-28", "2026-01-01", "2026-01-31")]
    [InlineData("2026-01-01", "2026-01-31", "2025-12-01", "2025-12-31")]
    [InlineData("2026-04-01", "2026-06-30", "2026-01-01", "2026-03-31")] // A quarter
    [InlineData("2026-01-01", "2026-08-15", "2025-01-01", "2025-08-15")] // The year so far
    [InlineData("2026-01-01", "2026-08-31", "2025-01-01", "2025-08-31")]
    [InlineData("2026-12-02", "2026-12-31", "2026-11-02", "2026-12-01")] // 30 days
    [InlineData("2026-12-05", "2026-12-05", "2026-12-04", "2026-12-04")] // One day
    public void Before_ComparesLikeWithLike(string from, string to, string expectedFrom, string expectedTo)
        => ComparisonPeriod.Before(Day(from), Day(to)).Should().Be((Day(expectedFrom), Day(expectedTo)));

    private static DateOnly Day(string value) => DateOnly.Parse(value, CultureInfo.InvariantCulture);
}
