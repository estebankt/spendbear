using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Spending.Domain.Entities;

namespace SpendBear.ApiTests;

/// <summary>
/// API tests for Spending Module endpoints.
/// Tests the full HTTP request/response cycle including routing, authentication, serialization, and business logic.
/// </summary>
[Collection("API Tests")]
public class SpendingModuleApiTests : ApiTestBase
{
    [Fact]
    public async Task CreateCategory_WithValidData_ReturnsCreated()
    {
        // Arrange
        var request = new
        {
            name = "Food & Dining",
            description = "Restaurants, groceries, and food delivery"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/spending/categories", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var category = await response.Content.ReadFromJsonAsync<CategoryResponse>();
        category.Should().NotBeNull();
        category!.Id.Should().NotBeEmpty();
        category.Name.Should().Be("Food & Dining");
        category.Description.Should().Be("Restaurants, groceries, and food delivery");
    }

    [Fact]
    public async Task Category_CanBeChanged_WithinTheRules()
    {
        async Task<HttpResponseMessage> Create(string name, string? icon = null, string? color = null) =>
            await Client.PostAsJsonAsync("/api/spending/categories", new { name, icon, color });

        var bees = await (await Create("Beekeeping", "pets", "olive")).Content.ReadFromJsonAsync<CategoryResponse>();
        var url = $"/api/spending/categories/{bees!.Id}";
        await Create("Climbing");

        foreach (var (name, icon, color) in new[]
                 {
                     ("climbing", "pets", "olive"), // Taken, in lower case
                     ("GROCERIES", "pets", "olive"), // Taken by a system category
                     (" ", "pets", "olive"),
                     ("Bees", "<script>", "olive"),
                     ("Bees", "pets", "#ff0000")
                 })
        {
            (await Client.PutAsJsonAsync(url, new { name, icon, color })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
            (await Create(name, icon, color)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        // Its own name in other letters is fine
        (await Client.PutAsJsonAsync(url, new { name = " beekeeping ", icon = "work", color = "teal" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await Client.GetFromJsonAsync<List<System.Text.Json.JsonElement>>("/api/spending/categories");
        var changed = categories!.Single(c => c.GetProperty("id").GetGuid() == bees.Id);
        changed.GetProperty("name").GetString().Should().Be("beekeeping");
        changed.GetProperty("icon").GetString().Should().Be("work");
        changed.GetProperty("color").GetString().Should().Be("teal");

        var system = categories!.First(c => c.GetProperty("isSystemCategory").GetBoolean()).GetProperty("id").GetGuid();
        (await Client.PutAsJsonAsync($"/api/spending/categories/{system}", new { name = "Mine" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client.DeleteAsync($"/api/spending/categories/{system}?moveTo={bees.Id}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // The development test user starts with a few
        for (var i = categories!.Count(c => !c.GetProperty("isSystemCategory").GetBoolean()); i < 50; i++)
            (await Create($"Category {i}")).StatusCode.Should().Be(HttpStatusCode.Created);
        var refused = await Create("One too many");
        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await refused.Content.ReadAsStringAsync()).Should().Contain("Category.TooMany");
    }

    [Fact]
    public async Task BuiltInCategory_StaysHidden_WhileTheCustomerHasTheirOwnOfThatName()
    {
        async Task<List<CategoryResponse>> SalariesAsync() =>
            (await Client.GetFromJsonAsync<List<CategoryResponse>>("/api/spending/categories"))!
                .Where(c => c.Name.Equals("salary", StringComparison.OrdinalIgnoreCase)).ToList();

        var builtIn = (await SalariesAsync()).Should().ContainSingle().Subject;
        builtIn.IsSystemCategory.Should().BeTrue();

        // Now the API refuses this name, so this stands for a category from before it was built in
        var created = await Client.PostAsJsonAsync("/api/spending/categories", new { name = "Paycheck" });
        var own = (await created.Content.ReadFromJsonAsync<CategoryResponse>())!;
        await using (var connection = new Npgsql.NpgsqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            await using var rename = new Npgsql.NpgsqlCommand("""UPDATE spending.categories SET "Name" = 'salary' WHERE "Id" = @id""", connection);
            rename.Parameters.AddWithValue("id", own.Id);
            await rename.ExecuteNonQueryAsync();
        }

        (await SalariesAsync()).Should().ContainSingle().Which.Id.Should().Be(own.Id);

        var url = $"/api/spending/categories/{own.Id}";
        (await Client.PutAsJsonAsync(url, new { name = "Salary", icon = "work", color = "teal" })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Client.PutAsJsonAsync(url, new { name = "Wages" })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SalariesAsync()).Should().ContainSingle().Which.Id.Should().Be(builtIn.Id);
    }

    [Fact]
    public async Task GetCategories_AfterCreatingCategory_ReturnsCategories()
    {
        // Arrange - Create a category first
        var createRequest = new { name = "Transportation", description = "Gas, parking, public transit" };
        await Client.PostAsJsonAsync("/api/spending/categories", createRequest);

        // Act
        var response = await Client.GetAsync("/api/spending/categories");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var categories = await response.Content.ReadFromJsonAsync<List<CategoryResponse>>();
        categories.Should().NotBeNull();
        categories.Should().ContainSingle(c => c.Name == "Transportation");
    }

    [Fact]
    public async Task CreateTransaction_WithValidData_ReturnsCreated()
    {
        // Arrange - Create category first
        var categoryRequest = new { name = "Food", description = "Food expenses" };
        var categoryResponse = await Client.PostAsJsonAsync("/api/spending/categories", categoryRequest);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>();

        var transactionRequest = new
        {
            amount = 50.75m,
            currency = "USD",
            date = DateTime.UtcNow,
            description = "Lunch at Italian restaurant",
            categoryId = category!.Id,
            type = "Expense"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/spending/transactions", transactionRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var transaction = await response.Content.ReadFromJsonAsync<TransactionResponse>();
        transaction.Should().NotBeNull();
        transaction!.Id.Should().NotBeEmpty();
        transaction.Amount.Should().Be(50.75m);
        transaction.Currency.Should().Be("USD");
        transaction.Description.Should().Be("Lunch at Italian restaurant");
        transaction.Type.Should().Be("Expense");
    }

    [Fact]
    public async Task GetTransactions_AfterCreatingTransaction_ReturnsTransactions()
    {
        // Arrange - Create category and transaction
        var categoryRequest = new { name = "Shopping", description = "Retail purchases" };
        var categoryResponse = await Client.PostAsJsonAsync("/api/spending/categories", categoryRequest);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>();

        var transactionRequest = new
        {
            amount = 99.99m,
            currency = "USD",
            date = DateTime.UtcNow,
            description = "New shoes",
            categoryId = category!.Id,
            type = "Expense"
        };
        await Client.PostAsJsonAsync("/api/spending/transactions", transactionRequest);

        // Act
        var response = await Client.GetAsync("/api/spending/transactions");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var paged = await response.Content.ReadFromJsonAsync<PagedTransactionResponse>();
        paged.Should().NotBeNull();
        paged!.Items.Should().Contain(t => t.Description == "New shoes");
    }

    [Fact]
    public async Task UpdateTransaction_WithValidData_ReturnsOk()
    {
        // Arrange - Create category and transaction
        var categoryRequest = new { name = "Fun Activities", description = "Movies, games" };
        var categoryResponse = await Client.PostAsJsonAsync("/api/spending/categories", categoryRequest);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>();

        var createRequest = new
        {
            amount = 25.00m,
            currency = "USD",
            date = DateTime.UtcNow,
            description = "Movie tickets",
            categoryId = category!.Id,
            type = "Expense"
        };
        var createResponse = await Client.PostAsJsonAsync("/api/spending/transactions", createRequest);
        var transaction = await createResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        var updateRequest = new
        {
            amount = 30.00m,
            currency = "USD",
            date = DateTime.UtcNow,
            description = "Movie tickets with popcorn",
            categoryId = category.Id,
            type = "Expense"
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/spending/transactions/{transaction!.Id}", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await response.Content.ReadFromJsonAsync<TransactionResponse>();
        updated.Should().NotBeNull();
        updated!.Amount.Should().Be(30.00m);
        updated.Description.Should().Be("Movie tickets with popcorn");
    }

    [Fact]
    public async Task DeleteTransaction_WithValidId_ReturnsNoContent()
    {
        // Arrange - Create category and transaction
        var categoryRequest = new { name = "Health", description = "Medical expenses" };
        var categoryResponse = await Client.PostAsJsonAsync("/api/spending/categories", categoryRequest);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>();

        var createRequest = new
        {
            amount = 15.00m,
            currency = "USD",
            date = DateTime.UtcNow,
            description = "Pharmacy",
            categoryId = category!.Id,
            type = "Expense"
        };
        var createResponse = await Client.PostAsJsonAsync("/api/spending/transactions", createRequest);
        var transaction = await createResponse.Content.ReadFromJsonAsync<TransactionResponse>();

        // Act
        var response = await Client.DeleteAsync($"/api/spending/transactions/{transaction!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deletion
        var getResponse = await Client.GetAsync("/api/spending/transactions");
        var paged = await getResponse.Content.ReadFromJsonAsync<PagedTransactionResponse>();
        paged!.Items.Should().NotContain(t => t.Id == transaction.Id);
    }

    [Fact]
    public async Task CreateTransaction_WithInvalidAmount_ReturnsBadRequest()
    {
        // Arrange
        var categoryRequest = new { name = "Test", description = "Test" };
        var categoryResponse = await Client.PostAsJsonAsync("/api/spending/categories", categoryRequest);
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>();

        var invalidRequest = new
        {
            amount = -50.00m, // Invalid negative amount
            currency = "USD",
            date = DateTime.UtcNow,
            description = "Test",
            categoryId = category!.Id,
            type = "Expense"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/spending/transactions", invalidRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // DTOs for deserialization
    private record CategoryResponse(Guid Id, string Name, string? Description, bool IsSystemCategory = false);

    private record TransactionResponse(
        Guid Id,
        decimal Amount,
        string Currency,
        DateTime Date,
        string Description,
        Guid CategoryId,
        string Type);

    private record PagedTransactionResponse(
        List<TransactionResponse> Items,
        int TotalCount,
        int PageNumber,
        int PageSize);
}
