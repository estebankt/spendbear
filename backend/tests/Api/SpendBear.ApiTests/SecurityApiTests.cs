using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Identity.Application;
using Identity.Application.Abstractions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using SpendBear.SharedKernel;

namespace SpendBear.ApiTests;

/// <summary>Customers signed in with real tokens, signed by a test key instead of Auth0.</summary>
public class SecurityApiTests : ApiTestBase
{
    private const string Issuer = "https://test-issuer/";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("a-key-that-only-exists-in-these-tests"));

    private readonly FakeVerifiedEmails _emails = new();
    private readonly FakeLogins _logins = new();
    private WebApplicationFactory<Program> _app = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _app = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimits:StatementUploadsPerHour", "2");
            builder.UseSetting("Cors:AllowedOrigins:0", "https://spendbear.example");
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IVerifiedEmailProvider>(_emails);
                services.AddSingleton<ILoginRemover>(_logins);
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    options.Authority = null;
                    options.ConfigurationManager = null;
                    options.Configuration = new();
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidIssuer = Issuer,
                        ValidateAudience = false,
                        IssuerSigningKey = Key
                    };
                });
            });
        });
    }

    public override async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        await base.DisposeAsync();
    }

    [Fact]
    public async Task Register_UsesTheVerifiedEmail_NotTheOneInTheRequest()
    {
        var ana = SignIn("auth0|ana", "ana@example.com");

        var response = await ana.PostAsJsonAsync("/api/identity/register",
            new { email = "victim@example.com", firstName = "Ana", lastName = "" });

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var me = await ana.GetFromJsonAsync<JsonElement>("/api/identity/me");
        me.GetProperty("email").GetString().Should().Be("ana@example.com");
    }

    [Fact]
    public async Task Register_WithUnverifiedEmail_IsRefused()
    {
        var response = await RegisterAsync(SignIn("auth0|eve", email: null));

        (await ErrorCodeAsync(response)).Should().Be("User.EmailNotVerified");
    }

    [Fact]
    public async Task Register_ManyTimesAtOnce_MakesOneAccount()
    {
        var ana = SignIn("auth0|ana", "ana@example.com");

        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => RegisterAsync(ana)));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        var ids = await Task.WhenAll(responses.Select(response => response.Content.ReadAsStringAsync()));
        ids.Distinct().Should().ContainSingle();
    }

    [Fact]
    public async Task Register_WithTheAddressOfAnotherLogin_IsRefused()
    {
        await CustomerAsync("ana");

        var response = await RegisterAsync(SignIn("google|ana", "ana@example.com"));

        (await ErrorCodeAsync(response)).Should().Be("User.EmailNotUnique");
    }

    [Fact]
    public async Task Categories_OfSomeoneElse_CannotBeUsed()
    {
        var ana = await CustomerAsync("ana");
        var ben = await CustomerAsync("ben");
        var anasCategory = await CreateCategoryAsync(ana, "Ana's");
        var bensCategory = await CreateCategoryAsync(ben, "Ben's");

        var refused = await ben.PostAsJsonAsync("/api/spending/transactions", Transaction(anasCategory));
        (await ErrorCodeAsync(refused)).Should().Be("Category.NotAvailable");

        var created = await ben.PostAsJsonAsync("/api/spending/transactions", Transaction(bensCategory));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = await IdAsync(created);
        var moved = await ben.PutAsJsonAsync($"/api/spending/transactions/{id}", Transaction(anasCategory));
        (await ErrorCodeAsync(moved)).Should().Be("Category.NotAvailable");

        var budget = await ben.PostAsJsonAsync("/api/budgets", Budget(anasCategory));
        (await ErrorCodeAsync(budget)).Should().Be("Category.NotAvailable");

        var bensBudget = await ben.PostAsJsonAsync("/api/budgets", Budget(bensCategory));
        var movedBudget = await ben.PutAsJsonAsync($"/api/budgets/{await IdAsync(bensBudget)}", Budget(anasCategory));
        (await ErrorCodeAsync(movedBudget)).Should().Be("Category.NotAvailable");

        var renamed = await ben.PutAsJsonAsync($"/api/spending/categories/{anasCategory}", new { name = "Ben was here" });
        (await ErrorCodeAsync(renamed)).Should().Be("Category.NotAvailable");
        var deleted = await ben.DeleteAsync($"/api/spending/categories/{anasCategory}?moveTo={bensCategory}");
        (await ErrorCodeAsync(deleted)).Should().Be("Category.NotAvailable");
        var movedToAnas = await ben.DeleteAsync($"/api/spending/categories/{bensCategory}?moveTo={anasCategory}");
        (await ErrorCodeAsync(movedToAnas)).Should().Be("Category.InvalidReplacement");

        var anasBudget = await IdAsync(await ana.PostAsJsonAsync("/api/budgets", Budget(anasCategory)));
        (await ErrorCodeAsync(await ben.PutAsJsonAsync($"/api/budgets/{anasBudget}/paused", new { isPaused = true })))
            .Should().Be("Budget.NotFound");
    }

    [Fact]
    public async Task DataOfSomeoneElse_CannotBeSeenOrChanged()
    {
        var ana = await CustomerAsync("ana");
        var ben = await CustomerAsync("ben");
        var category = await CreateCategoryAsync(ana, "Ana's");
        var bensCategory = await CreateCategoryAsync(ben, "Ben's");
        var budget = await IdAsync(await ana.PostAsJsonAsync("/api/budgets", Budget(category)));
        var transaction = await IdAsync(await ana.PostAsJsonAsync("/api/spending/transactions", Transaction(category, 500)));
        var anaId = (await ana.GetFromJsonAsync<JsonElement>("/api/identity/me")).GetProperty("id").GetGuid();
        await AddStatementAsync(anaId);
        await WaitUntilAsync(async () => (await StoredRowsAsync(anaId))["notifications.\"Notifications\""] > 0 && await PendingEventsAsync() == 0);

        var now = DateTime.UtcNow;
        string[] lists =
        [
            "/api/spending/transactions", "/api/spending/categories", "/api/budgets", "/api/notifications",
            "/api/statement-import", $"/api/analytics/summary/monthly?year={now.Year}&month={now.Month}"
        ];
        async Task<string[]> ReadAsync(HttpClient client) => await Task.WhenAll(lists.Select(url => client.GetStringAsync(url)));
        var before = await ReadAsync(ana);
        var statement = JsonDocument.Parse(before[4]).RootElement[0].GetProperty("id").GetGuid();
        var alert = JsonDocument.Parse(before[3]).RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        var row = (await ana.GetFromJsonAsync<JsonElement>($"/api/statement-import/{statement}"))
            .GetProperty("parsedTransactions")[0].GetProperty("id").GetGuid();

        HttpResponseMessage[] attempts =
        [
            await ben.PutAsJsonAsync($"/api/spending/transactions/{transaction}", Transaction(bensCategory)),
            await ben.DeleteAsync($"/api/spending/transactions/{transaction}"),
            await ben.PutAsJsonAsync($"/api/budgets/{budget}", Budget(bensCategory)),
            await ben.DeleteAsync($"/api/budgets/{budget}"),
            await ben.PutAsync($"/api/notifications/{alert}/read", null),
            await ben.GetAsync($"/api/statement-import/{statement}"),
            await ben.PutAsJsonAsync($"/api/statement-import/{statement}/transactions",
                new { updates = new[] { new { parsedTransactionId = row, description = "Changed" } } }),
            await ben.PostAsync($"/api/statement-import/{statement}/confirm", null),
            await ben.PostAsync($"/api/statement-import/{statement}/retry", null),
            await ben.PostAsync($"/api/statement-import/{statement}/cancel", null)
        ];

        // Answers with success, but only for Ben's own
        (await ben.PutAsync("/api/notifications/read", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        attempts.Should().OnlyContain(response => (int)response.StatusCode >= 400 && (int)response.StatusCode < 500);
        (await ReadAsync(ana)).Should().Equal(before);
        var bens = string.Concat(await ReadAsync(ben)) + string.Concat(await Task.WhenAll(attempts.Select(r => r.Content.ReadAsStringAsync())));
        foreach (var id in new[] { category, budget, transaction, statement, alert, row })
            bens.Should().NotContain(id.ToString());

        async Task<int> UnreadAsync() => (await ana.GetFromJsonAsync<JsonElement>("/api/notifications?unreadOnly=true")).GetProperty("totalCount").GetInt32();
        (await UnreadAsync()).Should().BePositive();
        (await ana.PutAsync("/api/notifications/read", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await UnreadAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateTransaction_WithNegativeAmount_IsRefused()
    {
        var ana = await CustomerAsync("ana");
        var category = await CreateCategoryAsync(ana, "Food");
        var id = await IdAsync(await ana.PostAsJsonAsync("/api/spending/transactions", Transaction(category)));

        var response = await ana.PutAsJsonAsync($"/api/spending/transactions/{id}", Transaction(category, -5));

        (await ErrorCodeAsync(response)).Should().Be("UpdateTransaction.InvalidAmount");
    }

    [Fact]
    public async Task ExportAndDelete_CoverOneCustomerOnly()
    {
        var ana = await CustomerAsync("ana");
        var ben = await CustomerAsync("ben");
        foreach (var customer in new[] { ana, ben })
        {
            var category = await CreateCategoryAsync(customer, "Food");
            (await customer.PutAsJsonAsync("/api/notifications/preferences", Preferences())).EnsureSuccessStatusCode();
            // Over the limit, so that there is an alert to delete too
            (await customer.PostAsJsonAsync("/api/budgets", Budget(category))).EnsureSuccessStatusCode();
            (await customer.PostAsJsonAsync("/api/spending/transactions", Transaction(category, 500))).EnsureSuccessStatusCode();
        }
        var anaId = (await ana.GetFromJsonAsync<JsonElement>("/api/identity/me")).GetProperty("id").GetGuid();
        var benId = (await ben.GetFromJsonAsync<JsonElement>("/api/identity/me")).GetProperty("id").GetGuid();
        await AddStatementAsync(anaId);
        await AddStatementAsync(benId);
        await WaitUntilAsync(async () => (await StoredRowsAsync(anaId))["notifications.\"Notifications\""] > 0
            && (await StoredRowsAsync(benId))["notifications.\"Notifications\""] > 0
            && await PendingEventsAsync() == 0);
        (await StoredRowsAsync(anaId)).Should().OnlyContain(table => table.Value > 0, "every table must be covered");
        var bensRows = await StoredRowsAsync(benId);

        var export = await ana.GetFromJsonAsync<JsonElement>("/api/identity/me/export");
        export.GetProperty("profile").GetProperty("email").GetString().Should().Be("ana@example.com");
        export.GetProperty("transactions").GetArrayLength().Should().Be(1);
        export.GetProperty("transactions")[0].GetProperty("category").GetString().Should().Be("Food");
        export.GetProperty("budgets").GetArrayLength().Should().Be(1);
        export.GetProperty("categories").GetArrayLength().Should().Be(1);
        export.GetProperty("statementImports").GetArrayLength().Should().Be(1);
        export.GetProperty("notifications").GetArrayLength().Should().BeGreaterThan(0);
        export.GetProperty("alertPreferences").GetArrayLength().Should().Be(1);
        export.GetRawText().Should().NotContain("ben@example.com");

        (await ana.DeleteAsync("/api/identity/me")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        _logins.Removed.Should().Equal("auth0|ana");

        (await StoredRowsAsync(anaId)).Should().OnlyContain(table => table.Value == 0);
        (await StoredRowsAsync(benId)).Should().BeEquivalentTo(bensRows);
        (await ana.GetAsync("/api/identity/me")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await RegisterAsync(ana)).StatusCode.Should().Be(HttpStatusCode.OK, "a deleted customer can start again");
    }

    [Fact]
    public async Task Delete_WhenAuth0Fails_CanBeRepeated()
    {
        var ana = await CustomerAsync("ana");
        _logins.Fails = true;

        var response = await ana.DeleteAsync("/api/identity/me");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().Should().Be("User.LoginNotRemoved");
        _logins.Fails = false;
        (await ana.DeleteAsync("/api/identity/me")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        _logins.Removed.Should().Equal("auth0|ana");
    }

    [Fact]
    public async Task Delete_WhenLoginsCannotBeRemoved_DeletesNothing()
    {
        var ana = await CustomerAsync("ana");
        await CreateCategoryAsync(ana, "Food");
        var id = (await ana.GetFromJsonAsync<JsonElement>("/api/identity/me")).GetProperty("id").GetGuid();
        var before = await StoredRowsAsync(id);
        _logins.IsAvailable = false;

        var response = await ana.DeleteAsync("/api/identity/me");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().Should().Be("User.DeletionUnavailable");
        (await StoredRowsAsync(id)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Alerts_FollowThePreferences()
    {
        var ana = await CustomerAsync("ana");
        var defaults = await ana.GetFromJsonAsync<JsonElement>("/api/notifications/preferences");
        defaults.GetProperty("nearLimit").GetBoolean().Should().BeTrue();
        defaults.GetProperty("overLimit").GetBoolean().Should().BeTrue();
        defaults.GetProperty("defaultWarningPercent").GetDecimal().Should().Be(80);
        (await ErrorCodeAsync(await ana.PutAsJsonAsync("/api/notifications/preferences", Preferences(percent: 0))))
            .Should().Be("AlertPreferences.InvalidPercent");

        // Two quick changes can both be the first
        await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
            (await ana.PutAsJsonAsync("/api/notifications/preferences", Preferences(nearLimit: false))).EnsureSuccessStatusCode()));
        var category = await CreateCategoryAsync(ana, "Food");
        (await ana.PostAsJsonAsync("/api/budgets", Budget(category))).EnsureSuccessStatusCode();
        (await ana.PostAsJsonAsync("/api/spending/transactions", Transaction(category, 85))).EnsureSuccessStatusCode();
        await WaitUntilAsync(async () => await PendingEventsAsync() == 0);
        (await ana.PostAsJsonAsync("/api/spending/transactions", Transaction(category, 85))).EnsureSuccessStatusCode();

        JsonElement alerts = default;
        await WaitUntilAsync(async () =>
        {
            alerts = (await ana.GetFromJsonAsync<JsonElement>("/api/notifications")).GetProperty("items");
            return alerts.GetArrayLength() > 0 && await PendingEventsAsync() == 0;
        });
        alerts.EnumerateArray().Select(a => a.GetProperty("type").GetString()).Should().Equal("BudgetExceeded");
    }

    [Fact]
    public async Task Delete_WhileEventsAreStillWaiting_LeavesNothingBehind()
    {
        var ana = await CustomerAsync("ana");
        var id = (await ana.GetFromJsonAsync<JsonElement>("/api/identity/me")).GetProperty("id").GetGuid();
        var category = await CreateCategoryAsync(ana, "Food");
        await ana.PostAsJsonAsync("/api/budgets", Budget(category));
        await Task.WhenAll(Enumerable.Range(0, 30).Select(_ =>
            ana.PostAsJsonAsync("/api/spending/transactions", Transaction(category, 50))));

        (await ana.DeleteAsync("/api/identity/me")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        await Task.Delay(1500); // Several rounds of the event processor
        (await StoredRowsAsync(id)).Should().OnlyContain(table => table.Value == 0);
    }

    [Fact]
    public async Task Uploads_AreLimitedPerCustomer()
    {
        var ana = await CustomerAsync("ana");
        var ben = await CustomerAsync("ben");

        (await UploadAsync(ana)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await UploadAsync(ana)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var third = await UploadAsync(ana);

        third.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        third.Headers.RetryAfter.Should().NotBeNull();
        (await third.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().Should().Be("RateLimit.Exceeded");
        (await UploadAsync(ben)).StatusCode.Should().Be(HttpStatusCode.BadRequest, "the limit is per customer");
        (await ana.GetAsync("/api/identity/me")).StatusCode.Should().Be(HttpStatusCode.OK, "only uploads are stopped");
    }

    [Theory]
    [InlineData("https://spendbear.example", true)]
    [InlineData("https://evil.example", false)]
    public async Task Cors_AllowsOnlyOurSites(string origin, bool allowed)
    {
        using var client = _app.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        var response = await client.GetAsync("/health");

        response.Headers.Contains("Access-Control-Allow-Origin").Should().Be(allowed);
    }

    [Fact]
    public async Task Token_SignedWithAnotherKey_IsRefused()
    {
        var other = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("some-other-key-that-is-long-enough-too"));

        (await SignIn("auth0|ana", "ana@example.com", other).GetAsync("/api/identity/me"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private async Task<HttpClient> CustomerAsync(string name)
    {
        var client = SignIn($"auth0|{name}", $"{name}@example.com");
        (await RegisterAsync(client)).EnsureSuccessStatusCode();
        return client;
    }

    private HttpClient SignIn(string auth0Id, string? email, SecurityKey? key = null)
    {
        var token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            Issuer,
            claims: [new Claim("sub", auth0Id)],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key ?? Key, SecurityAlgorithms.HmacSha256)));
        _emails.ByToken[token] = email;

        var client = _app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client)
        => client.PostAsJsonAsync("/api/identity/register", new { firstName = "Test", lastName = "" });

    private static object Transaction(Guid categoryId, decimal amount = 5) => new
    {
        amount, currency = "USD", date = DateTime.UtcNow.Date, description = "Lunch", categoryId, type = "Expense"
    };

    private static object Preferences(bool nearLimit = true, decimal percent = 75) => new
    {
        nearLimit, overLimit = true, defaultWarningPercent = percent
    };

    private static object Budget(Guid categoryId) => new
    {
        name = "Food", amount = 100, currency = "USD", period = "Monthly",
        startDate = DateTime.UtcNow.Date, // Not the 1st: on the month's last day the next period exists already
        categoryId, warningThreshold = 80
    };

    private static async Task<Guid> CreateCategoryAsync(HttpClient client, string name)
        => await IdAsync(await client.PostAsJsonAsync("/api/spending/categories", new { name, description = "" }));

    private static async Task<Guid> IdAsync(HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client)
        => client.PostAsync("/api/statement-import/upload",
            new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "file", "statement.pdf" } });

    private async Task AddStatementAsync(Guid userId)
    {
        using var scope = _app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StatementImport.Infrastructure.Persistence.StatementImportDbContext>();
        var upload = StatementImport.Domain.Entities.StatementUpload.Create(userId, "statement.pdf").Value;
        upload.StartParsing("text");
        upload.CompleteParsing([new(upload.Id, DateTime.UtcNow, "Lunch", 5, "USD", Guid.NewGuid(), "LUNCH 5.00")]);
        context.Add(upload);
        await context.SaveChangesAsync();
    }

    /// <summary>Rows per table that has a user, found in the database, so a new table can't be forgotten.</summary>
    private async Task<Dictionary<string, long>> StoredRowsAsync(Guid userId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        var tables = new Dictionary<string, string>
        {
            ["identity.\"Users\""] = "\"Id\" = @id",
            ["shared.outbox_messages"] = "payload::text LIKE '%' || @id::text || '%'"
        };
        await using (var command = new NpgsqlCommand(
            "SELECT table_schema, table_name FROM information_schema.columns WHERE column_name = 'UserId'", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                tables[$"{reader.GetString(0)}.\"{reader.GetString(1)}\""] = "\"UserId\" = @id";
        }

        var rows = new Dictionary<string, long>();
        foreach (var (table, filter) in tables)
        {
            await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table} WHERE {filter}", connection);
            command.Parameters.AddWithValue("id", userId);
            rows[table] = (long)(await command.ExecuteScalarAsync())!;
        }
        return rows;
    }

    private async Task<long> PendingEventsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT count(*) FROM shared.outbox_messages WHERE processed_at IS NULL", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await condition()) return;
            await Task.Delay(200);
        }
        throw new TimeoutException("The events were not handled in 20 seconds");
    }

    private sealed class FakeVerifiedEmails : IVerifiedEmailProvider
    {
        public Dictionary<string, string?> ByToken { get; } = [];

        public Task<Result<string>> GetVerifiedEmailAsync(string accessToken, CancellationToken cancellationToken = default)
            => Task.FromResult(ByToken.GetValueOrDefault(accessToken) is { } email
                ? Result.Success(email)
                : Result.Failure<string>(IdentityErrors.EmailNotVerified));
    }

    private sealed class FakeLogins : ILoginRemover
    {
        public bool IsAvailable { get; set; } = true;
        public bool Fails { get; set; }
        public List<string> Removed { get; } = [];

        public Task<Result> RemoveAsync(string auth0UserId, CancellationToken cancellationToken = default)
        {
            if (Fails)
                return Task.FromResult(Result.Failure(IdentityErrors.LoginNotRemoved));
            Removed.Add(auth0UserId);
            return Task.FromResult(Result.Success());
        }
    }
}
