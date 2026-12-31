using Budgets.Domain.Enums;
using Budgets.Domain.Events;
using SpendBear.SharedKernel;

namespace Budgets.Domain.Entities;

/// <summary>
/// A spending limit for one period. When a period ends the budget renews: a new row is
/// created for the next period and this one stays as history. Rows of the same budget
/// share a <see cref="SeriesId"/>.
/// </summary>
public sealed class Budget : AggregateRoot
{
    // Dates are the customer's calendar dates marked as UTC, so "today" can be up to
    // 14 hours ahead of UTC, or 12 hours behind it, depending on where the customer is.
    private static readonly TimeSpan FurthestAheadOfUtc = TimeSpan.FromHours(14);
    private static readonly TimeSpan FurthestBehindUtc = TimeSpan.FromHours(12);

    // Private constructor for EF Core
    private Budget() { }

    private Budget(Guid id) : base(id) { }

    public string Name { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public BudgetPeriod Period { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? CategoryId { get; private set; } // Null = all categories
    public decimal CurrentSpent { get; private set; }

    /// <summary>The highest alert level. From here on the budget counts as near its limit.</summary>
    public decimal WarningThreshold { get; private set; }

    // Empty for budgets from before there could be several levels
    private List<decimal> _alertLevels = [];

    /// <summary>Percentages at which the customer gets an alert, lowest first.</summary>
    public IReadOnlyList<decimal> AlertLevels => _alertLevels.Count > 0 ? _alertLevels : [WarningThreshold];

    /// <summary>The highest level already reported in this period, so each is reported once.</summary>
    public decimal? AlertedLevel { get; private set; }

    public bool IsExceeded { get; private set; }
    public bool WarningTriggered { get; private set; }

    /// <summary>A paused budget still counts and renews, but sends no alerts.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Shared by every period of the same budget.</summary>
    public Guid SeriesId { get; private set; }

    /// <summary>
    /// Start of the first period. Later periods are counted from here, so a budget that
    /// starts on the 31st returns to the 31st after a short month.
    /// </summary>
    public DateTime AnchorDate { get; private set; }

    /// <summary>True for the newest period of a series, the one that renews.</summary>
    public bool IsLatestPeriod { get; private set; }

    /// <summary>When CurrentSpent was last worked out from the transactions. Null = never.</summary>
    public DateTime? SpentCalculatedAt { get; private set; }

    public decimal RemainingAmount => Amount - CurrentSpent;
    public decimal PercentageUsed => Amount > 0 ? (CurrentSpent / Amount) * 100 : 0;

    public static Result<Budget> Create(
        string name,
        decimal amount,
        string currency,
        BudgetPeriod period,
        DateTime startDate,
        Guid userId,
        Guid? categoryId = null,
        params IReadOnlyCollection<decimal> alertLevels)
    {
        if (alertLevels.Count == 0)
            alertLevels = [80];

        var error = Validate(name, amount, alertLevels);
        if (error != null)
            return Result.Failure<Budget>(error);

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            return Result.Failure<Budget>(new Error("Budget.InvalidCurrency", "Currency must be a 3-letter code"));

        if (userId == Guid.Empty)
            return Result.Failure<Budget>(new Error("Budget.InvalidUser", "User ID cannot be empty"));

        var id = Guid.NewGuid();
        return Result.Success(CreatePeriod(
            id, id, name, amount, currency, period, startDate, startDate, userId, categoryId, alertLevels));
    }

    /// <summary>
    /// Changes the budget. Work out the spending again afterwards with <see cref="UpdateSpent"/>:
    /// the dates or category may have changed.
    /// </summary>
    public Result Update(
        string name,
        decimal amount,
        BudgetPeriod period,
        DateTime startDate,
        Guid? categoryId,
        params IReadOnlyCollection<decimal> alertLevels)
    {
        var error = Validate(name, amount, alertLevels);
        if (error != null)
            return Result.Failure(error);

        // Keep the original anchor unless the schedule itself changed
        if (period != Period || startDate != StartDate)
            AnchorDate = startDate;

        Name = name;
        Amount = amount;
        Period = period;
        StartDate = startDate;
        EndDate = LastMomentBefore(NextPeriodStart());
        CategoryId = categoryId;
        SetAlertLevels(alertLevels);

        // Only clears flags. A newly crossed limit is reported by UpdateSpent.
        IsExceeded = IsExceeded && IsOverLimit();
        WarningTriggered = WarningTriggered && IsOverThreshold();
        if (AlertedLevel > (ReachedLevel() ?? -1))
            AlertedLevel = ReachedLevel();

        RaiseDomainEvent(new BudgetUpdatedEvent(Id, UserId));
        return Result.Success();
    }

    /// <summary>
    /// Sets the total spent in this period, and raises an alert if it newly crossed a limit.
    /// Setting the same total again changes nothing, so it is safe to repeat.
    /// </summary>
    public void UpdateSpent(decimal totalSpent, DateTime now)
    {
        // SpentCalculatedAt changes the row even when the total didn't. If two servers calculate
        // at once, the slower one then notices and starts over instead of storing an old total.
        CurrentSpent = totalSpent;
        SpentCalculatedAt = now;

        var newlyExceeded = !IsExceeded && IsOverLimit();
        var reached = ReachedLevel();
        var newlyWarned = reached is not null && (AlertedLevel is null || reached > AlertedLevel);

        IsExceeded = IsOverLimit();
        WarningTriggered = IsOverThreshold();
        AlertedLevel = reached;

        // Nobody needs an alert about a period that is over. What a paused budget reaches is
        // remembered above, so resuming it doesn't send old alerts.
        if (HasEnded(now) || IsPaused)
            return;

        if (newlyExceeded)
        {
            RaiseDomainEvent(new BudgetExceededEvent(
                Id, UserId, Name, Amount, CurrentSpent, CurrentSpent - Amount));
        }
        else if (newlyWarned && !IsExceeded)
        {
            RaiseDomainEvent(new BudgetWarningEvent(
                Id, UserId, Name, Amount, CurrentSpent, PercentageUsed, reached!.Value));
        }
    }

    /// <summary>
    /// Creates the budget for the next period and leaves this one as history.
    /// </summary>
    public Result<Budget> Renew()
    {
        if (!IsLatestPeriod)
            return Result.Failure<Budget>(new Error("Budget.AlreadyRenewed", "This budget has already been renewed"));

        IsLatestPeriod = false;

        var next = CreatePeriod(
            Guid.NewGuid(), SeriesId, Name, Amount, Currency, Period,
            NextPeriodStart(), AnchorDate, UserId, CategoryId, AlertLevels);
        next.IsPaused = IsPaused;
        return Result.Success(next);
    }

    public void SetPaused(bool isPaused) => IsPaused = isPaused;

    /// <summary>Its category was deleted. Work out the spending again afterwards.</summary>
    public void MoveToCategory(Guid categoryId) => CategoryId = categoryId;

    /// <summary>Makes this the period that renews again, after later ones were removed.</summary>
    public void MarkAsLatestPeriod() => IsLatestPeriod = true;

    /// <summary>Keeps this period as history, with none after it.</summary>
    public void StopRenewing() => IsLatestPeriod = false;

    /// <summary>
    /// Budgets that end before this moment are due to renew. It is ahead of now, so the next
    /// period already exists when the day changes for customers ahead of UTC.
    /// </summary>
    public static DateTime RenewalCutoff(DateTime now) => now + FurthestAheadOfUtc;

    /// <summary>True once the period is over for every customer, wherever they are.</summary>
    public bool HasEnded(DateTime now) => EndDate + FurthestBehindUtc < now;

    public bool IsInPeriod(DateTime date)
    {
        return date >= StartDate && date <= EndDate;
    }

    private bool IsOverLimit() => CurrentSpent > Amount;

    private bool IsOverThreshold() => CurrentSpent > 0 && PercentageUsed >= WarningThreshold;

    private decimal? ReachedLevel() =>
        CurrentSpent > 0 ? AlertLevels.Where(level => PercentageUsed >= level).Select(level => (decimal?)level).Max() : null;

    private void SetAlertLevels(IReadOnlyCollection<decimal> levels)
    {
        _alertLevels = levels.Distinct().Order().ToList();
        WarningThreshold = _alertLevels[^1];
    }

    private static Budget CreatePeriod(
        Guid id,
        Guid seriesId,
        string name,
        decimal amount,
        string currency,
        BudgetPeriod period,
        DateTime startDate,
        DateTime anchorDate,
        Guid userId,
        Guid? categoryId,
        IReadOnlyCollection<decimal> alertLevels)
    {
        var budget = new Budget(id)
        {
            SeriesId = seriesId,
            Name = name,
            Amount = amount,
            Currency = currency,
            Period = period,
            StartDate = startDate,
            AnchorDate = anchorDate,
            UserId = userId,
            CategoryId = categoryId,
            IsLatestPeriod = true
        };
        budget.SetAlertLevels(alertLevels);
        budget.EndDate = LastMomentBefore(budget.NextPeriodStart());

        budget.RaiseDomainEvent(new BudgetCreatedEvent(id, userId, name, amount, currency, categoryId));
        return budget;
    }

    private DateTime NextPeriodStart()
    {
        var periods = 1;
        DateTime next;
        while ((next = AddPeriods(AnchorDate, Period, periods)) <= StartDate)
            periods++;

        return next;
    }

    private static DateTime AddPeriods(DateTime date, BudgetPeriod period, int count)
    {
        return period switch
        {
            BudgetPeriod.Daily => date.AddDays(count),
            BudgetPeriod.Weekly => date.AddDays(7 * count),
            BudgetPeriod.Monthly => date.AddMonths(count),
            BudgetPeriod.Yearly => date.AddYears(count),
            _ => throw new ArgumentException($"Unknown budget period: {period}")
        };
    }

    // A microsecond is the smallest step PostgreSQL stores, so no transaction falls between periods
    private static DateTime LastMomentBefore(DateTime date) => date.AddMicroseconds(-1);

    private static Error? Validate(string name, decimal amount, IReadOnlyCollection<decimal> alertLevels)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new Error("Budget.InvalidName", "Budget name cannot be empty");

        if (name.Length > 100)
            return new Error("Budget.NameTooLong", "Budget name cannot exceed 100 characters");

        if (amount <= 0)
            return new Error("Budget.InvalidAmount", "Budget amount must be greater than zero");

        if (amount > Amounts.Max)
            return Amounts.TooLarge;

        if (alertLevels.Count is 0 or > 5)
            return new Error("Budget.InvalidAlertLevels", "Choose between 1 and 5 alert levels");

        if (alertLevels.Any(level => level is < 0 or > 100))
            return new Error("Budget.InvalidThreshold", "Alert levels must be between 0 and 100");

        return null;
    }
}
