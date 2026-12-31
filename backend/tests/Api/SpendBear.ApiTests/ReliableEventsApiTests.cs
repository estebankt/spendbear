using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Analytics.Infrastructure.Persistence;
using Analytics.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Notifications.Infrastructure.Persistence;
using Npgsql;
using SpendBear.Infrastructure.Core.Outbox;
using Spending.Domain.Entities;
using Spending.Infrastructure.Data;
using StatementImport.Domain.Events;

namespace SpendBear.ApiTests;

/// <summary>
/// Totals keep matching the transactions when saves fail, events repeat, or two servers run at once.
/// </summary>
[Collection("API Tests")]
public class ReliableEventsApiTests : ApiTestBase
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTime Today = DateTime.UtcNow.Date;

    [Fact]
    public async Task Save_WhenTheEventCannotBeStored_StoresNothing()
    {
        var category = await CreateCategoryAsync();
        var description = Guid.NewGuid().ToString();

        await SqlAsync("ALTER TABLE shared.outbox_messages RENAME TO outbox_broken");
        HttpResponseMessage response;
        try
        {
            response = await PostTransactionAsync(category, 10m, description);
        }
        finally
        {
            await SqlAsync("ALTER TABLE shared.outbox_broken RENAME TO outbox_messages");
        }

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        (await TransactionsAsync()).Should().NotContain(t => t.Description == description);
    }

    [Fact]
    public async Task RepeatedEvents_OnTwoServers_ChangeNothing()
    {
        var category = await CreateCategoryAsync();
        await PostAsync("/api/budgets", new
        {
            name = "Test", amount = 100m, currency = "USD", period = "Monthly", startDate = Today, categoryId = category, warningThreshold = 80
        });
        for (var i = 0; i < 10; i++)
            (await PostTransactionAsync(category, 20.10m)).EnsureSuccessStatusCode();

        var importId = await ImportAsync(category, 5m, 7m);
        await WaitUntilProcessedAsync();

        async Task CheckAsync()
        {
            (await SpentInMonthAsync(category)).Should().Be(213m);
            (await BudgetSpentAsync(category)).Should().Be(213m);
            (await TransactionsAsync()).Count(t => t.ImportId == importId).Should().Be(2);
        }

        await CheckAsync();
        var alerts = await CountNotificationsAsync();
        alerts.Should().BeGreaterThan(0);

        for (var round = 0; round < 3; round++)
        {
            await SqlAsync("UPDATE shared.outbox_messages SET processed_at = NULL");
            await Task.WhenAll(Processor.ProcessPendingAsync(default), Processor.ProcessPendingAsync(default));
            await WaitUntilProcessedAsync();
        }

        await CheckAsync();
        (await CountNotificationsAsync()).Should().Be(alerts);
        (await SqlAsync("SELECT string_agg(event_type || ': ' || last_error, '; ') FROM shared.outbox_messages"))
            .Should().Be(DBNull.Value, "conflicts between servers are resolved right away");
    }

    [Fact]
    public async Task FailedEvent_WaitsLongerEachTime_ThenIsReportedAndCanBeReplayed()
    {
        var id = Guid.NewGuid();
        await InsertEventAsync(id, "Missing.Event, Missing", "{}");
        (await Client.GetAsync("/health/events")).StatusCode.Should().Be(HttpStatusCode.OK);

        await EventuallyAsync(async () => (await ReadAsync<int>(id, "retry_count")).Should().Be(1));
        (await SqlAsync($"SELECT next_attempt_at > NOW() + INTERVAL '2 seconds' FROM shared.outbox_messages WHERE id = '{id}'"))
            .Should().Be(true);

        // Its ninth failure is behind it, so the next one is the last
        await SqlAsync($"UPDATE shared.outbox_messages SET retry_count = 9, next_attempt_at = NULL WHERE id = '{id}'");
        await EventuallyAsync(async () => (await ReadAsync<int>(id, "retry_count")).Should().Be(10));
        (await SqlAsync($"SELECT failed_at IS NOT NULL FROM shared.outbox_messages WHERE id = '{id}'")).Should().Be(true);
        (await Client.GetAsync("/health/events")).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await Client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);

        // The cause is fixed, here by giving it a type that exists
        await SqlAsync($$"""
            UPDATE shared.outbox_messages
            SET event_type = 'Spending.Domain.Events.TransactionDeletedEvent, Spending.Domain',
                payload = '{"UserId": "{{UserId}}", "Type": "Expense", "Date": "2025-01-01T00:00:00Z"}'
            WHERE id = '{{id}}'
            """);
        await SqlAsync(await File.ReadAllTextAsync(ReplayScript()));

        await WaitUntilProcessedAsync();
        (await Client.GetAsync("/health/events")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OutboxTable_FromBeforeRetriesHadDelays_IsUpgradedAndKeepsStoppedEventsStopped()
    {
        var id = Guid.NewGuid();
        await SqlAsync("ALTER TABLE shared.outbox_messages RENAME TO outbox_paused");
        try
        {
            await SqlAsync("""
                CREATE TABLE shared.outbox_messages (
                    id UUID PRIMARY KEY, event_type TEXT NOT NULL, payload JSONB NOT NULL, occurred_on TIMESTAMPTZ NOT NULL,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(), processed_at TIMESTAMPTZ NULL,
                    retry_count INTEGER NOT NULL DEFAULT 0, last_error TEXT NULL, source_module TEXT NOT NULL DEFAULT '')
                """);
            await InsertEventAsync(id, "Old.Event, Old", "{}", retryCount: 5);

            for (var i = 0; i < 2; i++)
                await OutboxTableInitializer.EnsureOutboxTableAsync(
                    ConnectionString, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);

            (await SqlAsync($"SELECT failed_at IS NOT NULL FROM shared.outbox_messages WHERE id = '{id}'")).Should().Be(true);
        }
        finally
        {
            await SqlAsync("DROP TABLE IF EXISTS shared.outbox_messages; ALTER TABLE shared.outbox_paused RENAME TO outbox_messages");
        }
    }

    [Fact]
    public async Task Reconciliation_CorrectsWrongAndMissingMonthlyTotals()
    {
        var category = await CreateCategoryAsync();
        (await PostTransactionAsync(category, 30m)).EnsureSuccessStatusCode();
        (await PostTransactionAsync(category, 40m, date: Today.AddMonths(-2))).EnsureSuccessStatusCode();
        await WaitUntilProcessedAsync();

        var thisMonth = new DateTime(Today.Year, Today.Month, 1).ToString("yyyy-MM-dd");
        await SqlAsync($"""UPDATE analytics.analytic_snapshots SET "SpendingByCategory" = '{"{}"}' WHERE "SnapshotDate" = '{thisMonth}'""");
        await SqlAsync($"""DELETE FROM analytics.analytic_snapshots WHERE "SnapshotDate" <> '{thisMonth}'""");

        await Factory.Services.GetServices<IHostedService>().OfType<AnalyticsReconciliationService>().Single().RunOnceAsync(default);

        (await SpentInMonthAsync(category)).Should().Be(30m);
        (await SpentInMonthAsync(category, Today.AddMonths(-2))).Should().Be(40m);
    }

    private string ConnectionString =>
        Factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")!;

    private OutboxProcessor Processor =>
        Factory.Services.GetServices<IHostedService>().OfType<OutboxProcessor>().Single();

    private static string ReplayScript()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "SpendBear.sln")))
            folder = folder.Parent!;
        return Path.Combine(folder.FullName, "scripts", "replay-failed-events.sql");
    }

    private async Task<object?> SqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }

    private async Task<T> ReadAsync<T>(Guid id, string column) =>
        (T)(await SqlAsync($"SELECT {column} FROM shared.outbox_messages WHERE id = '{id}'"))!;

    private Task InsertEventAsync(Guid id, string type, string payload, int retryCount = 0) => SqlAsync($"""
        INSERT INTO shared.outbox_messages (id, event_type, payload, occurred_on, retry_count)
        VALUES ('{id}', '{type}', '{payload}', NOW(), {retryCount})
        """);

    private async Task<Guid> ImportAsync(Guid category, params decimal[] amounts)
    {
        var @event = new StatementImportConfirmedEvent(Guid.NewGuid(), UserId,
            [.. amounts.Select(a => new ConfirmedTransactionData(Today, "Imported", a, "USD", category))]);
        var type = $"{typeof(StatementImportConfirmedEvent).FullName}, {typeof(StatementImportConfirmedEvent).Assembly.GetName().Name}";
        await InsertEventAsync(@event.EventId, type, JsonSerializer.Serialize(@event));
        return @event.StatementUploadId;
    }

    /// <summary>Waits for events and the events that those cause.</summary>
    private Task WaitUntilProcessedAsync() => EventuallyAsync(async () =>
        (await SqlAsync("SELECT COUNT(*) FROM shared.outbox_messages WHERE processed_at IS NULL")).Should().Be(0L));

    private static async Task EventuallyAsync(Func<Task> assertion)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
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

    private async Task<List<Transaction>> TransactionsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SpendingDbContext>().Set<Transaction>().AsNoTracking().ToListAsync();
    }

    private async Task<int> CountNotificationsAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<NotificationsDbContext>().Notifications.CountAsync();
    }

    private async Task<decimal> SpentInMonthAsync(Guid category, DateTime? date = null)
    {
        var month = date ?? Today;
        var summary = await Client.GetFromJsonAsync<JsonElement>($"/api/analytics/summary/monthly?year={month.Year}&month={month.Month}");
        return summary.GetProperty("spendingByCategory").TryGetProperty(category.ToString(), out var total) ? total.GetDecimal() : 0;
    }

    private async Task<decimal> BudgetSpentAsync(Guid category)
    {
        var budgets = await Client.GetFromJsonAsync<JsonElement>("/api/budgets");
        return budgets.EnumerateArray()
            .Single(b => b.GetProperty("categoryId").ValueKind == JsonValueKind.String && b.GetProperty("categoryId").GetGuid() == category)
            .GetProperty("currentSpent").GetDecimal();
    }

    private async Task<Guid> CreateCategoryAsync() =>
        (await PostAsync("/api/spending/categories", new { name = $"Category {Guid.NewGuid()}", description = "" }))
            .GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> PostTransactionAsync(Guid category, decimal amount, string description = "Test", DateTime? date = null) =>
        Client.PostAsJsonAsync("/api/spending/transactions", new
        {
            amount, currency = "USD", date = date ?? Today, description, categoryId = category, type = "Expense"
        });

    private async Task<JsonElement> PostAsync(string url, object body)
    {
        var response = await Client.PostAsJsonAsync(url, body);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
