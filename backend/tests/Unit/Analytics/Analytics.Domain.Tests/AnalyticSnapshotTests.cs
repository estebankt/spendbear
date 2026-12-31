using Analytics.Domain.Entities;
using Analytics.Domain.Enums;
using FluentAssertions;

namespace Analytics.Domain.Tests;

public class AnalyticSnapshotTests
{
    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var snapshotDate = new DateOnly(2025, 11, 1);
        var period = SnapshotPeriod.Monthly;
        var totalIncome = 5000m;
        var totalExpense = 3000m;
        var spendingByCategory = new Dictionary<Guid, decimal>
        {
            { Guid.NewGuid(), 1500m },
            { Guid.NewGuid(), 1500m }
        };
        var incomeByCategory = new Dictionary<Guid, decimal>
        {
            { Guid.NewGuid(), 5000m }
        };

        // Act
        var result = AnalyticSnapshot.Create(
            userId,
            snapshotDate,
            period,
            totalIncome,
            totalExpense,
            spendingByCategory,
            incomeByCategory
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value.UserId.Should().Be(userId);
        result.Value.SnapshotDate.Should().Be(snapshotDate);
        result.Value.Period.Should().Be(period);
        result.Value.TotalIncome.Should().Be(totalIncome);
        result.Value.TotalExpense.Should().Be(totalExpense);
        result.Value.NetBalance.Should().Be(2000m);
        result.Value.SpendingByCategory.Should().BeEquivalentTo(spendingByCategory);
        result.Value.IncomeByCategory.Should().BeEquivalentTo(incomeByCategory);
    }

    [Fact]
    public void Create_WithEmptyUserId_ShouldFail()
    {
        // Act
        var result = AnalyticSnapshot.Create(
            Guid.Empty,
            new DateOnly(2025, 11, 1),
            SnapshotPeriod.Monthly,
            1000m,
            500m,
            new Dictionary<Guid, decimal>(),
            new Dictionary<Guid, decimal>()
        );

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("AnalyticSnapshot.Create");
        result.Error.Message.Should().Contain("UserId cannot be empty");
    }

    [Fact]
    public void Create_ShouldCalculateNetBalanceCorrectly()
    {
        // Arrange
        var totalIncome = 10000m;
        var totalExpense = 6500m;

        // Act
        var result = AnalyticSnapshot.Create(
            Guid.NewGuid(),
            new DateOnly(2025, 11, 1),
            SnapshotPeriod.Monthly,
            totalIncome,
            totalExpense,
            new Dictionary<Guid, decimal>(),
            new Dictionary<Guid, decimal>()
        );

        // Assert
        result.Value.NetBalance.Should().Be(3500m);
    }

    [Theory]
    [InlineData(SnapshotPeriod.Daily)]
    [InlineData(SnapshotPeriod.Weekly)]
    [InlineData(SnapshotPeriod.Monthly)]
    [InlineData(SnapshotPeriod.Yearly)]
    public void Create_WithDifferentPeriods_ShouldWork(SnapshotPeriod period)
    {
        // Act
        var result = AnalyticSnapshot.Create(
            Guid.NewGuid(),
            new DateOnly(2025, 11, 1),
            period,
            1000m,
            500m,
            new Dictionary<Guid, decimal>(),
            new Dictionary<Guid, decimal>()
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Period.Should().Be(period);
    }

    [Fact]
    public void NetBalance_WhenExpenseExceedsIncome_ShouldBeNegative()
    {
        // Arrange & Act
        var snapshot = AnalyticSnapshot.Create(
            Guid.NewGuid(),
            new DateOnly(2025, 11, 1),
            SnapshotPeriod.Monthly,
            1000m,
            1500m,
            new Dictionary<Guid, decimal>(),
            new Dictionary<Guid, decimal>()
        ).Value;

        // Assert
        snapshot.NetBalance.Should().Be(-500m);
    }

    [Fact]
    public void Create_WithEmptyDictionaries_ShouldWork()
    {
        // Act
        var result = AnalyticSnapshot.Create(
            Guid.NewGuid(),
            new DateOnly(2025, 11, 1),
            SnapshotPeriod.Monthly,
            0m,
            0m,
            new Dictionary<Guid, decimal>(),
            new Dictionary<Guid, decimal>()
        );

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.SpendingByCategory.Should().BeEmpty();
        result.Value.IncomeByCategory.Should().BeEmpty();
        result.Value.TotalIncome.Should().Be(0m);
        result.Value.TotalExpense.Should().Be(0m);
        result.Value.NetBalance.Should().Be(0m);
    }

    [Fact]
    public void Recalculate_ShouldReplaceTheTotals_HoweverOftenItRuns()
    {
        var food = Guid.NewGuid();
        var rent = Guid.NewGuid();
        var salary = Guid.NewGuid();
        var snapshot = AnalyticSnapshot.Create(Guid.NewGuid(), new DateOnly(2025, 11, 1), SnapshotPeriod.Monthly,
            999m, 999m, new Dictionary<Guid, decimal> { [Guid.NewGuid()] = 999m }, new Dictionary<Guid, decimal>()).Value;

        for (var i = 0; i < 2; i++)
        {
            snapshot.Recalculate(
                new Dictionary<Guid, decimal> { [food] = 99.99m, [rent] = 800m },
                new Dictionary<Guid, decimal> { [salary] = 2000m },
                DateTime.UtcNow);
        }

        snapshot.TotalExpense.Should().Be(899.99m);
        snapshot.TotalIncome.Should().Be(2000m);
        snapshot.NetBalance.Should().Be(1100.01m);
        snapshot.SpendingByCategory.Should().HaveCount(2);
        snapshot.CalculatedAt.Should().NotBeNull();
    }
}
