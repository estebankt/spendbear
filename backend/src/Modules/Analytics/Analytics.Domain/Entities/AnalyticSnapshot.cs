using SpendBear.SharedKernel;
using Analytics.Domain.Enums;

namespace Analytics.Domain.Entities;

public class AnalyticSnapshot : AggregateRoot
{
    public Guid UserId { get; private set; }
    public DateOnly SnapshotDate { get; private set; } // e.g., first day of the month
    public SnapshotPeriod Period { get; private set; }
    public decimal TotalIncome { get; private set; }
    public decimal TotalExpense { get; private set; }
    public decimal NetBalance { get; private set; }
    public Dictionary<Guid, decimal> SpendingByCategory { get; private set; } = new(); // CategoryId -> Amount
    public Dictionary<Guid, decimal> IncomeByCategory { get; private set; } = new(); // CategoryId -> Amount

    /// <summary>When the totals were last worked out from the transactions. Null = before that existed.</summary>
    public DateTime? CalculatedAt { get; private set; }

    // Private constructor for EF Core and internal use
    private AnalyticSnapshot() { }

    private AnalyticSnapshot(
        Guid id,
        Guid userId,
        DateOnly snapshotDate,
        SnapshotPeriod period,
        decimal totalIncome,
        decimal totalExpense,
        Dictionary<Guid, decimal> spendingByCategory,
        Dictionary<Guid, decimal> incomeByCategory)
        : base(id)
    {
        UserId = userId;
        SnapshotDate = snapshotDate;
        Period = period;
        TotalIncome = totalIncome;
        TotalExpense = totalExpense;
        NetBalance = totalIncome - totalExpense;
        SpendingByCategory = spendingByCategory;
        IncomeByCategory = incomeByCategory;
    }

    public static Result<AnalyticSnapshot> Create(
        Guid userId,
        DateOnly snapshotDate,
        SnapshotPeriod period,
        decimal totalIncome,
        decimal totalExpense,
        Dictionary<Guid, decimal> spendingByCategory,
        Dictionary<Guid, decimal> incomeByCategory)
    {
        if (userId == Guid.Empty)
        {
            return Result.Failure<AnalyticSnapshot>(new Error("AnalyticSnapshot.Create", "UserId cannot be empty."));
        }
        // Additional validation can be added here

        var analyticSnapshot = new AnalyticSnapshot(
            Guid.NewGuid(),
            userId,
            snapshotDate,
            period,
            totalIncome,
            totalExpense,
            spendingByCategory,
            incomeByCategory);

        // Add domain event if needed
        // analyticSnapshot.AddDomainEvent(new AnalyticSnapshotCreatedEvent(analyticSnapshot.Id));

        return Result.Success(analyticSnapshot);
    }

    /// <summary>
    /// Replaces the totals with ones worked out from the transactions. Doing it again changes nothing.
    /// </summary>
    public void Recalculate(
        Dictionary<Guid, decimal> spendingByCategory,
        Dictionary<Guid, decimal> incomeByCategory,
        DateTime now)
    {
        SpendingByCategory = spendingByCategory;
        IncomeByCategory = incomeByCategory;
        TotalExpense = spendingByCategory.Values.Sum();
        TotalIncome = incomeByCategory.Values.Sum();
        NetBalance = TotalIncome - TotalExpense;

        // Changes the row even when the totals didn't. If two servers calculate at once, the
        // slower one then notices and starts over instead of storing old totals.
        CalculatedAt = now;
    }
}
