using Analytics.Application.Abstractions;
using Analytics.Application.Features.Commands.RebuildAnalytics;
using Analytics.Application.Features.EventHandlers;
using Analytics.Application.Services;
using Analytics.Domain.Entities;
using Analytics.Domain.Enums;
using Analytics.Domain.Repositories;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SpendBear.SharedKernel;
using Spending.Domain.Entities;
using Spending.Domain.Events;

namespace Analytics.Application.Tests;

public class TransactionChangedEventHandlerTests
{
    private static readonly DateOnly November = new(2025, 11, 1);
    private static readonly DateOnly December = new(2025, 12, 1);

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();
    private readonly List<AnalyticSnapshot> _saved = [];
    private readonly Mock<IAnalyticSnapshotRepository> _repository = new();
    private readonly Mock<ITransactionReadService> _transactions = new();
    private readonly Mock<IAnalyticsUnitOfWork> _unitOfWork = new();
    private readonly TransactionChangedEventHandler _handler;
    private readonly RebuildAnalyticsHandler _rebuild;

    public TransactionChangedEventHandlerTests()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<AnalyticSnapshot>(), It.IsAny<CancellationToken>()))
            .Callback<AnalyticSnapshot, CancellationToken>((s, _) => _saved.Add(s));
        _repository.Setup(r => r.GetByUserIdAndDateAsync(
                _userId, It.IsAny<DateOnly>(), SnapshotPeriod.Monthly, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, DateOnly month, SnapshotPeriod _, CancellationToken _) =>
                _saved.SingleOrDefault(s => s.SnapshotDate == month));
        _repository.Setup(r => r.GetSnapshotsByUserIdAsync(
                _userId, null, null, SnapshotPeriod.Monthly, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => [.. _saved]);

        var calculator = new MonthlySnapshotCalculator(_repository.Object, _transactions.Object, TimeProvider.System);
        _handler = new TransactionChangedEventHandler(calculator, _unitOfWork.Object);
        _rebuild = new RebuildAnalyticsHandler(calculator, _unitOfWork.Object, NullLogger<RebuildAnalyticsHandler>.Instance);
    }

    private void TransactionsAre(params MonthlyCategoryTotal[] totals) =>
        _transactions.Setup(t => t.GetMonthlyTotalsAsync(_userId, It.IsAny<DateOnly?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, DateOnly? month, CancellationToken _) =>
                totals.Where(t => month is null || t.Month == month).ToList());

    private MonthlyCategoryTotal Expenses(DateOnly month, decimal total) => new(month, _categoryId, false, total);

    private static DateTime In(DateOnly month) => month.AddDays(14).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    [Fact]
    public async Task Created_DeliveredTwice_ShouldCountOnce()
    {
        TransactionsAre(Expenses(November, 150.50m), new MonthlyCategoryTotal(November, _categoryId, true, 2500m));
        var @event = new TransactionCreatedEvent(
            Guid.NewGuid(), _userId, 150.50m, "USD", TransactionType.Expense, _categoryId, In(November));

        await _handler.Handle(@event);
        await _handler.Handle(@event);

        var snapshot = _saved.Should().ContainSingle().Subject;
        snapshot.SnapshotDate.Should().Be(November);
        snapshot.TotalExpense.Should().Be(150.50m);
        snapshot.TotalIncome.Should().Be(2500m);
        snapshot.NetBalance.Should().Be(2349.50m);
        snapshot.SpendingByCategory[_categoryId].Should().Be(150.50m);
    }

    [Fact]
    public async Task Updated_MovedToAnotherMonth_ShouldRecalculateBoth()
    {
        TransactionsAre(Expenses(November, 50m));
        await _rebuild.Handle(new RebuildAnalyticsCommand(_userId), CancellationToken.None);
        TransactionsAre(Expenses(December, 50m));

        await _handler.Handle(new TransactionUpdatedEvent(
            Guid.NewGuid(), _userId, 50m, "USD", TransactionType.Expense, _categoryId, In(December),
            50m, TransactionType.Expense, _categoryId, In(November)));

        _saved.Single(s => s.SnapshotDate == November).TotalExpense.Should().Be(0);
        _saved.Single(s => s.SnapshotDate == December).TotalExpense.Should().Be(50m);
    }

    [Fact]
    public async Task Deleted_LastTransactionOfTheMonth_ShouldLeaveZero()
    {
        TransactionsAre(Expenses(November, 50m));
        await _rebuild.Handle(new RebuildAnalyticsCommand(_userId), CancellationToken.None);
        TransactionsAre();

        await _handler.Handle(new TransactionDeletedEvent(
            Guid.NewGuid(), _userId, 50m, "USD", TransactionType.Expense, _categoryId, In(November)));

        _saved.Should().ContainSingle().Which.TotalExpense.Should().Be(0);
        _saved[0].SpendingByCategory.Should().BeEmpty();
    }

    [Fact]
    public async Task Rebuild_ShouldAddMissingMonthsAndClearEmptyOnes()
    {
        TransactionsAre(Expenses(November, 50m));
        await _rebuild.Handle(new RebuildAnalyticsCommand(_userId), CancellationToken.None);
        TransactionsAre(Expenses(December, 70m));

        await _rebuild.Handle(new RebuildAnalyticsCommand(_userId), CancellationToken.None);

        _saved.Should().HaveCount(2);
        _saved.Single(s => s.SnapshotDate == November).TotalExpense.Should().Be(0);
        _saved.Single(s => s.SnapshotDate == December).TotalExpense.Should().Be(70m);
    }
}
