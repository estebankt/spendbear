using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Budgets.Infrastructure.Persistence;
using Budgets.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SpendBear.SharedKernel;

namespace SpendBear.ApiTests;

/// <summary>
/// Budgets follow the transactions, alert the customer, and renew.
/// </summary>
[Collection("API Tests")]
public class BudgetTrackingApiTests : ApiTestBase
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime Today = DateTime.UtcNow.Date;

    [Fact]
    public async Task Budget_FollowsTransactionsAsTheyAreCreatedEditedAndDeleted()
    {
        var category = await CreateCategoryAsync();
        await CreateTransactionAsync(category, 10.25m); // Before the budget exists

        var budget = await CreateBudgetAsync(category, 100m);
        budget.GetProperty("currentSpent").GetDecimal().Should().Be(10.25m);
        var id = budget.GetProperty("id").GetGuid();

        var transaction = await CreateTransactionAsync(category, 20.50m);
        await WaitForSpentAsync(id, 30.75m);

        await PutTransactionAsync(transaction, category, 40m);
        await WaitForSpentAsync(id, 50.25m);

        (await Client.DeleteAsync($"/api/spending/transactions/{transaction}")).EnsureSuccessStatusCode();
        await WaitForSpentAsync(id, 10.25m);
    }

    [Fact]
    public async Task Budget_AlertsOnceWhenExceeded_AndKeepsOtherSpendingOut()
    {
        var category = await CreateCategoryAsync();
        var other = await CreateCategoryAsync();
        var id = (await CreateBudgetAsync(category, 100m)).GetProperty("id").GetGuid();

        await CreateTransactionAsync(other, 500m);
        await CreateTransactionAsync(category, 60m, type: "Income");
        await CreateTransactionAsync(category, 150m);
        await WaitForSpentAsync(id, 150m);
        await CreateTransactionAsync(category, 1m);
        await WaitForSpentAsync(id, 151m);

        await EventuallyAsync(async () => (await AlertsForAsync(id)).Should().Equal("BudgetExceeded"));
        await Task.Delay(1000);
        (await AlertsForAsync(id)).Should().Equal("BudgetExceeded");
    }

    [Fact]
    public async Task Budget_ThatEnded_RenewsUpToTodayAndKeepsItsHistory()
    {
        var category = await CreateCategoryAsync();
        var start = Today.AddDays(-15);
        await CreateTransactionAsync(category, 30m, start.AddDays(1));
        await CreateTransactionAsync(category, 5m);
        var id = (await CreateBudgetAsync(category, 100m, "Weekly", start)).GetProperty("id").GetGuid();

        // Two servers at once
        await Task.WhenAll(RunMaintenanceAsync(), RunMaintenanceAsync());
        await RunMaintenanceAsync();

        var periods = await PeriodsAsync(id);
        periods.Select(p => p.StartDate).Take(3).Should().Equal(start, start.AddDays(7), start.AddDays(14));
        periods.Select(p => p.StartDate).Should().OnlyHaveUniqueItems();
        periods.Select(p => p.CurrentSpent).Take(3).Should().Equal(30m, 0m, 5m);
        periods.Count(p => p.IsLatestPeriod).Should().Be(1);

        var active = await Client.GetFromJsonAsync<JsonElement>("/api/budgets?activeOnly=true");
        active.EnumerateArray()
            .Where(b => b.GetProperty("categoryId").ValueKind == JsonValueKind.String
                && b.GetProperty("categoryId").GetGuid() == category)
            .Should().ContainSingle()
            .Which.GetProperty("startDate").GetDateTime().Should().Be(start.AddDays(14));
    }

    [Fact]
    public async Task EditingAndDeleting_ABudgetThatAlreadyRenewed_AppliesToItsNextPeriod()
    {
        var category = await CreateCategoryAsync();
        var id = (await CreateBudgetAsync(category, 100m, "Daily", Today)).GetProperty("id").GetGuid();
        await RenewAsync(id);
        (await PeriodsAsync(id)).Should().HaveCount(2);

        var edit = await Client.PutAsJsonAsync($"/api/budgets/{id}", new
        {
            name = "Edited", amount = 200m, period = "Daily", startDate = Today, categoryId = category, warningThreshold = 80
        });
        edit.StatusCode.Should().Be(HttpStatusCode.OK);
        await RenewAsync(id);
        (await PeriodsAsync(id)).Select(p => p.Amount).Should().Equal(200m, 200m);

        (await Client.DeleteAsync($"/api/budgets/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await RunMaintenanceAsync();
        (await PeriodsAsync(id)).Should().BeEmpty();
    }

    [Fact]
    public async Task EditingABudget_WhileItsSpendingIsUpdated_ShouldNotFail()
    {
        var category = await CreateCategoryAsync();
        var id = (await CreateBudgetAsync(category, 1000m)).GetProperty("id").GetGuid();

        for (var round = 1; round <= 10; round++)
        {
            await CreateTransactionAsync(category, 1m);
            var edits = await Task.WhenAll(Enumerable.Range(0, 3).Select(i => Client.PutAsJsonAsync($"/api/budgets/{id}", new
            {
                name = $"Edit {i}", amount = 500m + i, period = "Monthly", startDate = Today, categoryId = category, warningThreshold = 80
            })));
            edits.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        }

        await WaitForSpentAsync(id, 10m);
    }

    [Fact]
    public async Task Migration_BackfillsBudgetsFromBeforeRenewalExisted()
    {
        var category = await CreateCategoryAsync();
        var start = new DateTime(Today.Year, Today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        await CreateTransactionAsync(category, 42m);
        var previous = Guid.NewGuid();
        var current = Guid.NewGuid();

        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BudgetsDbContext>();
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("InitialBudgets");
            foreach (var (id, from) in new[] { (previous, start.AddMonths(-1)), (current, start) })
            {
                var to = from.AddMonths(1).AddSeconds(-1);
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO budgets."Budgets"
                        ("Id", "Name", "Amount", "Currency", "Period", "StartDate", "EndDate", "UserId",
                         "CategoryId", "CurrentSpent", "WarningThreshold", "IsExceeded", "WarningTriggered")
                    VALUES ({id}, 'Old', 100, 'USD', 0, {from}, {to}, {UserId}, {category}, 0, 80, FALSE, FALSE)
                    """);
            }
            await migrator.MigrateAsync();
        }

        await RunMaintenanceAsync();

        var currentPeriods = await PeriodsAsync(current);
        currentPeriods[0].CurrentSpent.Should().Be(42m);
        currentPeriods[0].EndDate.Should().Be(start.AddMonths(1).AddMicroseconds(-1));

        // The person already added this month by hand, so last month's budget doesn't renew
        (await PeriodsAsync(previous)).Should().ContainSingle().Which.IsLatestPeriod.Should().BeFalse();
    }

    [Fact]
    public async Task UserContactService_ReturnsTheRealAddress()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var contacts = scope.ServiceProvider.GetRequiredService<IUserContactService>();

        (await contacts.GetEmailAsync(UserId)).Should().Be("testuser@spendbear.com");
        (await contacts.GetEmailAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task SeveralAlertLevels_AndPausing_WorkThroughTheApi()
    {
        var category = await CreateCategoryAsync();
        var budget = await PostAsync("/api/budgets", new
        {
            name = "Levels", amount = 100m, currency = "USD", period = "Monthly", startDate = Today, categoryId = category,
            alertLevels = new[] { 75, 50 }
        });
        var id = budget.GetProperty("id").GetGuid();
        budget.GetProperty("alertLevels").EnumerateArray().Select(l => l.GetDecimal()).Should().Equal(50m, 75m);
        budget.GetProperty("warningThreshold").GetDecimal().Should().Be(75m);

        await CreateTransactionAsync(category, 55m);
        await EventuallyAsync(async () => (await AlertsForAsync(id)).Should().HaveCount(1));
        await CreateTransactionAsync(category, 25m);
        await EventuallyAsync(async () => (await AlertsForAsync(id)).Should().HaveCount(2));

        var paused = await Client.PutAsJsonAsync($"/api/budgets/{id}/paused", new { isPaused = true });
        paused.StatusCode.Should().Be(HttpStatusCode.OK);
        (await paused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isPaused").GetBoolean().Should().BeTrue();

        await CreateTransactionAsync(category, 100m);
        await WaitForSpentAsync(id, 180m);
        (await AlertsForAsync(id)).Should().HaveCount(2, "a paused budget sends no alerts");
    }

    [Fact]
    public async Task DeletingACategory_MovesItsTransactionsAndBudgets()
    {
        var old = await CreateCategoryAsync();
        var replacement = await CreateCategoryAsync();
        var transaction = await CreateTransactionAsync(old, 30m);
        await CreateTransactionAsync(replacement, 5m);
        var budget = (await CreateBudgetAsync(old, 100m)).GetProperty("id").GetGuid();

        (await Client.DeleteAsync($"/api/spending/categories/{old}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client.DeleteAsync($"/api/spending/categories/{old}?moveTo={old}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client.DeleteAsync($"/api/spending/categories/{old}?moveTo={replacement}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var moved = await Client.GetFromJsonAsync<JsonElement>($"/api/spending/transactions?categoryId={replacement}");
        moved.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("id").GetGuid()).Should().Contain(transaction).And.HaveCount(2);

        await WaitForSpentAsync(budget, 35m);
        var budgets = await Client.GetFromJsonAsync<JsonElement>("/api/budgets");
        budgets.EnumerateArray().Single(b => b.GetProperty("id").GetGuid() == budget)
            .GetProperty("categoryId").GetGuid().Should().Be(replacement);
    }

    private Task RunMaintenanceAsync() =>
        Factory.Services.GetServices<IHostedService>().OfType<BudgetMaintenanceService>().Single()
            .RunOnceAsync(CancellationToken.None);

    private async Task RenewAsync(Guid id)
    {
        if ((await PeriodsAsync(id)).Count > 1)
            return; // The background service got there first

        await using var scope = Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider
            .GetRequiredService<Budgets.Application.Features.Budgets.RenewBudget.RenewBudgetHandler>().Handle(id);
    }

    private async Task<List<Budgets.Domain.Entities.Budget>> PeriodsAsync(Guid seriesId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<BudgetsDbContext>().Budgets.AsNoTracking()
            .Where(b => b.SeriesId == seriesId).OrderBy(b => b.StartDate).ToListAsync();
    }

    private async Task<List<string>> AlertsForAsync(Guid budgetId)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var notifications = await scope.ServiceProvider
            .GetRequiredService<Notifications.Infrastructure.Persistence.NotificationsDbContext>()
            .Notifications.AsNoTracking().Where(n => n.UserId == UserId).ToListAsync();
        return notifications
            .Where(n => n.Metadata.TryGetValue("BudgetId", out var id) && id == budgetId.ToString())
            .Select(n => n.Type.ToString()).ToList();
    }

    private Task WaitForSpentAsync(Guid budgetId, decimal expected) => EventuallyAsync(async () =>
    {
        var budgets = await Client.GetFromJsonAsync<JsonElement>("/api/budgets");
        budgets.EnumerateArray().Single(b => b.GetProperty("id").GetGuid() == budgetId)
            .GetProperty("currentSpent").GetDecimal().Should().Be(expected);
    });

    private static async Task EventuallyAsync(Func<Task> assertion)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            try
            {
                await assertion();
                return;
            }
            catch (Exception) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(100);
            }
        }
    }

    private async Task<Guid> CreateCategoryAsync() =>
        (await PostAsync("/api/spending/categories",
        new { name = $"Category {Guid.NewGuid()}", description = "" })).GetProperty("id").GetGuid();

    private async Task<Guid> CreateTransactionAsync(Guid category, decimal amount, DateTime? date = null, string type = "Expense") =>
        (await PostAsync("/api/spending/transactions", TransactionBody(category, amount, date, type))).GetProperty("id").GetGuid();

    private async Task PutTransactionAsync(Guid id, Guid category, decimal amount) =>
        (await Client.PutAsJsonAsync($"/api/spending/transactions/{id}", TransactionBody(category, amount, null, "Expense")))
            .EnsureSuccessStatusCode();

    private static object TransactionBody(Guid category, decimal amount, DateTime? date, string type) =>
        new { amount, currency = "USD", date = date ?? Today, description = "Test", categoryId = category, type };

    private Task<JsonElement> CreateBudgetAsync(Guid category, decimal amount, string period = "Monthly", DateTime? start = null) =>
        PostAsync("/api/budgets", new
        {
            name = "Test", amount, currency = "USD", period, startDate = start ?? Today, categoryId = category, warningThreshold = 80
        });

    private async Task<JsonElement> PostAsync(string url, object body)
    {
        var response = await Client.PostAsJsonAsync(url, body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
