using Budgets.Application.Abstractions;
using Budgets.Application.Features.EventHandlers;
using Budgets.Application.Services;
using Budgets.Domain.Entities;
using Budgets.Domain.Enums;
using Budgets.Domain.Repositories;
using FluentAssertions;
using Moq;
using SpendBear.SharedKernel;
using Spending.Domain.Entities;
using Spending.Domain.Events;

namespace Budgets.Application.Tests.Features;

public class TransactionChangedEventHandlerTests
{
    private static readonly DateTime December = new(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime November = December.AddMonths(-1);

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();
    private readonly Mock<IBudgetRepository> _repository = new();
    private readonly Mock<ITransactionReadService> _transactions = new();
    private readonly Mock<IBudgetsUnitOfWork> _unitOfWork = new();
    private readonly TransactionChangedEventHandler _handler;

    public TransactionChangedEventHandlerTests()
    {
        _handler = new TransactionChangedEventHandler(
            _repository.Object,
            new BudgetSpendingCalculator(_transactions.Object, TimeProvider.System),
            _unitOfWork.Object);
    }

    private Budget BudgetWithSpending(DateTime start, decimal total, Guid? categoryId = null)
    {
        var budget = Budget.Create("Budget", 500m, "USD", BudgetPeriod.Monthly, start, _userId, categoryId).Value;
        _transactions
            .Setup(t => t.GetExpenseTotalAsync(
                _userId, "USD", categoryId, budget.StartDate, budget.EndDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(total);
        return budget;
    }

    private void ActiveOn(DateTime date, params Budget[] budgets) =>
        _repository.Setup(r => r.GetActiveBudgetsForUserAsync(_userId, date, It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. budgets]);

    private TransactionCreatedEvent Created(TransactionType type, DateTime date) =>
        new(Guid.NewGuid(), _userId, 50m, "USD", type, _categoryId, date);

    [Fact]
    public async Task Created_Expense_ShouldSetSpentFromTheTransactions()
    {
        var category = BudgetWithSpending(December, 120m, _categoryId);
        var global = BudgetWithSpending(December, 300m);
        ActiveOn(December, category, global);

        await _handler.Handle(Created(TransactionType.Expense, December));

        category.CurrentSpent.Should().Be(120m);
        global.CurrentSpent.Should().Be(300m);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Created_DeliveredTwice_ShouldNotCountTwice()
    {
        var budget = BudgetWithSpending(December, 50m);
        ActiveOn(December, budget);
        var @event = Created(TransactionType.Expense, December);

        await _handler.Handle(@event);
        await _handler.Handle(@event);

        budget.CurrentSpent.Should().Be(50m);
    }

    [Fact]
    public async Task Created_Income_ShouldDoNothing()
    {
        await _handler.Handle(Created(TransactionType.Income, December));

        _repository.VerifyNoOtherCalls();
        _unitOfWork.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Updated_MovedToAnotherMonth_ShouldRecalculateBothMonths()
    {
        var oldMonth = BudgetWithSpending(November, 0m);
        oldMonth.UpdateSpent(50m, November);
        var newMonth = BudgetWithSpending(December, 50m);
        ActiveOn(November, oldMonth);
        ActiveOn(December, newMonth);

        await _handler.Handle(new TransactionUpdatedEvent(
            Guid.NewGuid(), _userId, 50m, "USD", TransactionType.Expense, _categoryId, December,
            50m, TransactionType.Expense, _categoryId, November));

        oldMonth.CurrentSpent.Should().Be(0m);
        newMonth.CurrentSpent.Should().Be(50m);
    }

    [Fact]
    public async Task Updated_FromExpenseToIncome_ShouldRecalculate()
    {
        var budget = BudgetWithSpending(December, 0m);
        budget.UpdateSpent(50m, December);
        ActiveOn(December, budget);

        await _handler.Handle(new TransactionUpdatedEvent(
            Guid.NewGuid(), _userId, 50m, "USD", TransactionType.Income, _categoryId, December,
            50m, TransactionType.Expense, _categoryId, December));

        budget.CurrentSpent.Should().Be(0m);
    }

    [Fact]
    public async Task Deleted_Expense_ShouldRecalculate()
    {
        var budget = BudgetWithSpending(December, 0m);
        budget.UpdateSpent(50m, December);
        ActiveOn(December, budget);

        await _handler.Handle(new TransactionDeletedEvent(
            Guid.NewGuid(), _userId, 50m, "USD", TransactionType.Expense, _categoryId, December));

        budget.CurrentSpent.Should().Be(0m);
    }
}
