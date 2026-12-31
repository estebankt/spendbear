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
    public decimal WarningThreshold { get; private set; } // Percentage (e.g., 80 for 80%)
    public bool IsExceeded { get; private set; }
    public bool WarningTriggered { get; private set; }

    /// <summary>Shared by every period of the same budget.</summary>
    public Guid SeriesId { get; private set; }

    /// <summary>
    /// Start of the first period. Later periods are counted from here, so a budget that
    /// starts on the 31st returns to the 31st after a short month.
    /// </summary>
    public DateTime AnchorDate { get; private set; }

    /// <summary>True for the newest period of a series, the one that renews.</summary>
    public bool IsLatestPeriod { get; private set; }

    /// <summary>When CurrentSpent last changed. Null = never worked out from the transactions.</summary>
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
        decimal warningThreshold = 80)
    {
        var error = Validate(name, amount, warningThreshold);
        if (error != null)
            return Result.Failure<Budget>(error);

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            return Result.Failure<Budget>(new Error("Budget.InvalidCurrency", "Currency must be a 3-letter code"));

        if (userId == Guid.Empty)
            return Result.Failure<Budget>(new Error("Budget.InvalidUser", "User ID cannot be empty"));

        var id = Guid.NewGuid();
        return Result.Success(CreatePeriod(
            id, id, name, amount, currency, period, startDate, startDate, userId, categoryId, warningThreshold));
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
        decimal warningThreshold)
    {
        var error = Validate(name, amount, warningThreshold);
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
        WarningThreshold = warningThreshold;

        // Only clears flags. A newly crossed limit is reported by UpdateSpent.
        IsExceeded = IsExceeded && IsOverLimit();
        WarningTriggered = WarningTriggered && IsOverThreshold();

        RaiseDomainEvent(new BudgetUpdatedEvent(Id, UserId));
        return Result.Success();
    }

    /// <summary>
    /// Sets the total spent in this period, and raises an alert if it newly crossed a limit.
    /// Setting the same total again changes nothing, so it is safe to repeat.
    /// </summary>
    public void UpdateSpent(decimal totalSpent, DateTime now)
    {
        // Leave the row alone when nothing changed, so it doesn't clash with a customer's edit
        if (SpentCalculatedAt is null || CurrentSpent != totalSpent)
        {
            CurrentSpent = totalSpent;
            SpentCalculatedAt = now;
        }

        var newlyExceeded = !IsExceeded && IsOverLimit();
        var newlyWarned = !WarningTriggered && IsOverThreshold();

        IsExceeded = IsOverLimit();
        WarningTriggered = IsOverThreshold();

        // Nobody needs an alert about a period that is over
        if (HasEnded(now))
            return;

        if (newlyExceeded)
        {
            RaiseDomainEvent(new BudgetExceededEvent(
                Id, UserId, Name, Amount, CurrentSpent, CurrentSpent - Amount));
        }
        else if (newlyWarned && !IsExceeded)
        {
            RaiseDomainEvent(new BudgetWarningEvent(
                Id, UserId, Name, Amount, CurrentSpent, PercentageUsed, WarningThreshold));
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

        return Result.Success(CreatePeriod(
            Guid.NewGuid(), SeriesId, Name, Amount, Currency, Period,
            NextPeriodStart(), AnchorDate, UserId, CategoryId, WarningThreshold));
    }

    /// <summary>Makes this the period that renews again, after later ones were removed.</summary>
    public void MarkAsLatestPeriod() => IsLatestPeriod = true;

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
        decimal warningThreshold)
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
            WarningThreshold = warningThreshold,
            IsLatestPeriod = true
        };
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

    private static Error? Validate(string name, decimal amount, decimal warningThreshold)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new Error("Budget.InvalidName", "Budget name cannot be empty");

        if (name.Length > 100)
            return new Error("Budget.NameTooLong", "Budget name cannot exceed 100 characters");

        if (amount <= 0)
            return new Error("Budget.InvalidAmount", "Budget amount must be greater than zero");

        if (warningThreshold < 0 || warningThreshold > 100)
            return new Error("Budget.InvalidThreshold", "Warning threshold must be between 0 and 100");

        return null;
    }
}
