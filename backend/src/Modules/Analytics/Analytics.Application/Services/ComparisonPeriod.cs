namespace Analytics.Application.Services;

/// <summary>Which earlier period a range is compared with.</summary>
public static class ComparisonPeriod
{
    /// <summary>
    /// December 1 to 10 is compared with November 1 to 10, a year so far with the same days of the
    /// year before, and whole months with as many months before. Any other range is compared with
    /// the same number of days right before it.
    /// </summary>
    public static (DateOnly From, DateOnly To) Before(DateOnly from, DateOnly to)
    {
        if (from.Day == 1)
        {
            var months = (to.Year - from.Year) * 12 + to.Month - from.Month + 1;
            var wholeMonths = to.AddDays(1).Day == 1;

            if (wholeMonths && !(from.Month == 1 && from.Year == to.Year && months > 1))
                return (from.AddMonths(-months), from.AddDays(-1));
            if (months == 1)
                return (from.AddMonths(-1), to.AddMonths(-1));
            if (from.Month == 1 && from.Year == to.Year)
                return (from.AddYears(-1), to.AddYears(-1));
        }

        var days = to.DayNumber - from.DayNumber + 1;
        return (from.AddDays(-days), from.AddDays(-1));
    }
}
