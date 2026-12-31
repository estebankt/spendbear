using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Spending.Domain.Entities;
using Spending.Domain.ValueObjects;
using Spending.Infrastructure.Data;

namespace SpendBear.ApiTests;

public class TransactionListApiTests : ApiTestBase
{
    private const string Url = "/api/spending/transactions";
    private HttpClient _client = null!;
    private Guid _categoryId;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _client = Factory.CreateClient();
        var categories = await _client.GetFromJsonAsync<JsonElement>("/api/spending/categories");
        _categoryId = categories[0].GetProperty("id").GetGuid();

        // The development user starts with sample transactions
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SpendingDbContext>().Set<Transaction>().ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Totals_CoverEveryPage_AndEachRowIsOnOnePage()
    {
        // The same moment for all, so only the tie-breaker orders them
        for (var i = 1; i <= 7; i++)
            await AddAsync($"Coffee {i}", i);
        await AddAsync("Salary", 100, "Income");

        var pages = new List<JsonElement>();
        for (var page = 1; page <= 3; page++)
            pages.Add(await ListAsync($"pageSize=3&pageNumber={page}"));

        pages.Should().AllSatisfy(page =>
        {
            page.GetProperty("totalExpense").GetDecimal().Should().Be(28);
            page.GetProperty("totalIncome").GetDecimal().Should().Be(100);
            page.GetProperty("totalCount").GetInt32().Should().Be(8);
            page.GetProperty("totalPages").GetInt32().Should().Be(3);
        });
        pages.SelectMany(Descriptions).Should().OnlyHaveUniqueItems().And.HaveCount(8);
    }

    [Theory]
    [InlineData("coffee", new[] { "COFFEE Shop", "Iced coffee" })]
    [InlineData("  shop ", new[] { "COFFEE Shop" })]
    [InlineData("100%", new[] { "100% Cotton" })]
    [InlineData("a_b", new[] { "a_b" })]
    [InlineData(@"c\d", new[] { @"c\d" })]
    [InlineData("nothing like this", new string[0])]
    public async Task Search_FindsTheTextAsTyped_AndTotalsFollow(string search, string[] expected)
    {
        foreach (var description in new[] { "COFFEE Shop", "Iced coffee", "100% Cotton", "1000 Cotton", "a_b", "axb", @"c\d", "cd" })
            await AddAsync(description, 10);

        var page = await ListAsync($"search={Uri.EscapeDataString(search)}");

        Descriptions(page).Should().BeEquivalentTo(expected);
        page.GetProperty("totalExpense").GetDecimal().Should().Be(10 * expected.Length);
    }

    [Fact]
    public async Task OtherCurrencies_AreRefused_AndOldOnesStayOutOfTheTotals()
    {
        var refused = await PostAsync("Paris", 9, currency: "EUR");
        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().Should().Be("Currency.NotSupported");

        await AddAsync("Lunch", 5);
        using (var scope = Factory.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<SpendingDbContext>();
            var lunch = context.Set<Transaction>().Single();
            context.Add(Transaction.Create(Money.Create(9, "EUR").Value, lunch.Date, "Old", _categoryId, lunch.UserId, TransactionType.Expense).Value);
            await context.SaveChangesAsync();
        }

        var page = await ListAsync("");
        page.GetProperty("totalCount").GetInt32().Should().Be(2);
        page.GetProperty("totalExpense").GetDecimal().Should().Be(5);
        page.GetProperty("otherCurrencies").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task VeryLongSearch_IsRefused()
        => (await _client.GetAsync($"{Url}?search={new string('x', 201)}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

    [Fact]
    public async Task Summary_CoversExactlyTheChosenDays_AndThePeriodBefore()
    {
        await AddAsync("First day", 10, date: "2026-11-01T00:00:00Z");
        await AddAsync("Last day, late", 5, date: "2026-11-10T23:59:59Z");
        await AddAsync("Last day, too", 1, date: "2026-11-10T08:00:00Z");
        await AddAsync("Pay", 100, "Income", date: "2026-11-05T00:00:00Z");
        await AddAsync("Day after", 1000, date: "2026-11-11T00:00:00Z");
        await AddAsync("Same days a month before", 7, date: "2026-10-10T12:00:00Z");
        await AddAsync("Between the two", 2000, date: "2026-10-11T00:00:00Z");

        var summary = await _client.GetFromJsonAsync<JsonElement>("/api/analytics/summary?from=2026-11-01&to=2026-11-10");

        var current = summary.GetProperty("current");
        current.GetProperty("totalExpense").GetDecimal().Should().Be(16);
        current.GetProperty("totalIncome").GetDecimal().Should().Be(100);
        current.GetProperty("spendingByCategory").GetProperty(_categoryId.ToString()).GetDecimal().Should().Be(16);
        summary.GetProperty("previous").GetProperty("from").GetString().Should().Be("2026-10-01");
        summary.GetProperty("previous").GetProperty("totalExpense").GetDecimal().Should().Be(7);
        summary.GetProperty("dailySpending").EnumerateArray()
            .Select(d => (d.GetProperty("date").GetString(), d.GetProperty("amount").GetDecimal()))
            .Should().Equal(("2026-11-01", 10m), ("2026-11-10", 6m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("from=2026-11-01")]
    [InlineData("from=2026-11-02&to=2026-11-01")]
    [InlineData("from=2010-01-01&to=2026-01-01")]
    [InlineData("from=0001-01-01&to=0001-01-02")]
    [InlineData("from=yesterday&to=today")]
    public async Task Summary_RefusesAnImpossibleRange(string query)
        => (await _client.GetAsync($"/api/analytics/summary?{query}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

    [Fact]
    public async Task Csv_HasTheFilteredTransactions_AndNoFormulas()
    {
        await AddAsync("Coffee, \"large\"", 4.5m);
        await AddAsync("=1+1", 2, "Income");
        await AddAsync("Too early", 9, date: "2026-12-04T00:00:00Z");

        var response = await _client.GetAsync($"{Url}/export?startDate=2026-12-05&endDate=2026-12-05");

        response.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var lines = (await response.Content.ReadAsStringAsync()).Trim().Split("\r\n");
        lines[0].Should().Be("Date,Description,Category,Type,Amount,Currency,Notes");
        lines.Should().HaveCount(3);
        lines.Should().Contain(l => l.StartsWith("2026-12-05,\"Coffee, \"\"large\"\"\",") && l.EndsWith(",Expense,-4.50,USD,"));
        lines.Should().Contain(l => l.StartsWith("2026-12-05,'=1+1,") && l.EndsWith(",Income,2.00,USD,"));
    }

    [Fact]
    public async Task Notes_AreSaved_ListedAndExported()
    {
        var body = new { amount = 3m, currency = "USD", date = "2026-12-05T00:00:00Z", description = "Lunch", categoryId = _categoryId, type = "Expense" };
        async Task<HttpResponseMessage> Put(Guid id, string? notes) => await _client.PutAsJsonAsync($"{Url}/{id}",
            new { body.amount, body.currency, body.date, body.description, body.categoryId, body.type, notes });

        var created = await _client.PostAsJsonAsync(Url, body);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await Put(id, "With Ana, split")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await ListAsync("search=Lunch")).GetProperty("items")[0].GetProperty("notes").GetString().Should().Be("With Ana, split");
        (await _client.GetStringAsync($"{Url}/export")).Should().Contain(",USD,\"With Ana, split\"");

        (await Put(id, new string('x', 1001))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Put(id, " ")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ListAsync("search=Lunch")).GetProperty("items")[0].GetProperty("notes").ValueKind.Should().Be(JsonValueKind.Null);
    }

    private static IEnumerable<string> Descriptions(JsonElement page)
        => page.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("description").GetString()!);

    private Task<JsonElement> ListAsync(string query) => _client.GetFromJsonAsync<JsonElement>($"{Url}?{query}");

    private async Task AddAsync(string description, decimal amount, string type = "Expense", string date = "2026-12-05T00:00:00Z")
        => (await PostAsync(description, amount, type, date: date)).StatusCode.Should().Be(HttpStatusCode.Created);

    private Task<HttpResponseMessage> PostAsync(string description, decimal amount, string type = "Expense", string currency = "USD", string date = "2026-12-05T00:00:00Z")
        => _client.PostAsJsonAsync(Url, new { amount, currency, date, description, categoryId = _categoryId, type });
}
