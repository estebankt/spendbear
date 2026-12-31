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

    private static IEnumerable<string> Descriptions(JsonElement page)
        => page.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("description").GetString()!);

    private Task<JsonElement> ListAsync(string query) => _client.GetFromJsonAsync<JsonElement>($"{Url}?{query}");

    private async Task AddAsync(string description, decimal amount, string type = "Expense")
        => (await PostAsync(description, amount, type)).StatusCode.Should().Be(HttpStatusCode.Created);

    private Task<HttpResponseMessage> PostAsync(string description, decimal amount, string type = "Expense", string currency = "USD")
        => _client.PostAsJsonAsync(Url, new { amount, currency, date = "2026-12-05T00:00:00Z", description, categoryId = _categoryId, type });
}
