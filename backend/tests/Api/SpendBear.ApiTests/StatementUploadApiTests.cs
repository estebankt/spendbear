using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.SharedKernel;
using StatementImport.Application;
using StatementImport.Application.Abstractions;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace SpendBear.ApiTests;

/// <summary>Uploads real PDFs through the API, with the real background worker. Only the call to OpenAI is replaced.</summary>
public class StatementUploadApiTests : ApiTestBase
{
    private readonly FakeParser _ai = new();
    private WebApplicationFactory<Program> _app = null!;
    private HttpClient _client = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _app = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimits:StatementUploadsPerHour", "100");
            builder.ConfigureTestServices(AddWorkerWithFakeAi);
        });
        _client = _app.CreateClient();
    }

    private void AddWorkerWithFakeAi(IServiceCollection services)
    {
        services.AddSingleton<IStatementParsingService>(_ai);
        services.AddHostedService<StatementImport.Infrastructure.Services.StatementParsingWorker>();
    }

    public override async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        await base.DisposeAsync();
    }

    [Fact]
    public async Task Upload_IsParsedInTheBackground_AndKeepsNeitherPdfNorText()
    {
        var filesBefore = StoredPdfs();

        var upload = await UploadAndWaitAsync("COFFEE SHOP 4.50", [Row(5, "Coffee shop", 4.50m)], leftOut: 2);

        upload.GetProperty("status").GetString().Should().Be("PendingReview");
        upload.GetProperty("leftOutRows").GetInt32().Should().Be(2);
        upload.GetProperty("parsedTransactions").GetArrayLength().Should().Be(1);
        _ai.LastText.Should().Contain("COFFEE SHOP 4.50");
        StoredPdfs().Should().BeEquivalentTo(filesBefore);
        (await TextAsync(upload)).Should().BeNull();
    }

    [Fact]
    public async Task DeletingACategory_MovesTheRowsOfAnOpenImport()
    {
        async Task<Guid> Category(string name) => Id(await (await _client.PostAsJsonAsync(
            "/api/spending/categories", new { name })).Content.ReadFromJsonAsync<JsonElement>());
        var old = await Category("Old");
        var replacement = await Category("New");
        var upload = await UploadAndWaitAsync("COFFEE 4.50", [Row(5, "Coffee", 4.50m)]);
        var row = Id(upload.GetProperty("parsedTransactions")[0]);
        (await UpdateAsync(upload, new { parsedTransactionId = row, newCategoryId = old })).EnsureSuccessStatusCode();

        (await _client.DeleteAsync($"/api/spending/categories/{old}?moveTo={replacement}")).EnsureSuccessStatusCode();
        await UntilAsync(async () => (await _client.GetFromJsonAsync<JsonElement>($"/api/statement-import/{Id(upload)}"))
            .GetProperty("parsedTransactions")[0].GetProperty("effectiveCategoryId").GetGuid() == replacement);

        (await ConfirmAsync(upload)).EnsureSuccessStatusCode();
        (await LedgerAsync(1))[0].GetProperty("categoryId").GetGuid().Should().Be(replacement);
    }

    [Theory]
    [InlineData(null, "StatementImport.PdfHasNoText")]
    [InlineData("damaged", "StatementImport.PdfExtractionFailed")]
    public async Task Upload_UnreadablePdf_SaysWhy(string? content, string code)
    {
        var response = await PostAsync(content == "damaged" ? [1, 2, 3] : PdfWith(null));

        (await ErrorCodeAsync(response)).Should().Be(code);
    }

    [Fact]
    public async Task Progress_IsShownWhileParsing_AndDoesNotGetInTheWay()
    {
        _ai.Rows = [Row(5, "Coffee", 4.50m)];
        _ai.Progress = [new(3, 40), new(7, 90)];
        _ai.Delay = TimeSpan.FromSeconds(1);
        var id = Id(await (await PostAsync(PdfWith("COFFEE 4.50"))).Content.ReadFromJsonAsync<JsonElement>());

        await UntilAsync(async () => (await _client.GetFromJsonAsync<JsonElement>($"/api/statement-import/{id}")).GetProperty("progress")
            is { ValueKind: JsonValueKind.Object } progress && progress.GetProperty("transactionsFound").GetInt32() == 7
            && progress.GetProperty("percent").GetInt32() == 90);

        var upload = await WaitAsync(id);
        upload.GetProperty("status").GetString().Should().Be("PendingReview", "saving progress must not count as a change by the customer");
        upload.GetProperty("progress").ValueKind.Should().Be(JsonValueKind.Null);
        var list = await _client.GetFromJsonAsync<JsonElement>("/api/statement-import");
        list[0].GetProperty("transactionCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task TemporaryAiFailure_IsTriedAgain()
    {
        _ai.Failures.Enqueue(StatementImportErrors.AiParsingFailed);

        var upload = await UploadAndWaitAsync("COFFEE 4.50", [Row(5, "Coffee", 4.50m)]);

        upload.GetProperty("status").GetString().Should().Be("PendingReview");
        _ai.Calls.Should().Be(2);
    }

    [Fact]
    public async Task FailedStatement_CanBeRetriedWithoutUploadingAgain()
    {
        _ai.Failures.Enqueue(StatementImportErrors.ImportUnavailable);

        var failed = await UploadAndWaitAsync("COFFEE 4.50", [Row(5, "Coffee", 4.50m)]);
        failed.GetProperty("status").GetString().Should().Be("Failed");
        failed.GetProperty("canRetry").GetBoolean().Should().BeTrue();
        failed.GetProperty("errorMessage").GetString().Should().Be(StatementImportErrors.ImportUnavailable.Message);
        _ai.Calls.Should().Be(1, "a wrong setup doesn't fix itself");

        (await _client.PostAsync($"/api/statement-import/{Id(failed)}/retry", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        var upload = await WaitAsync(Id(failed));

        upload.GetProperty("status").GetString().Should().Be("PendingReview");
        (await ErrorCodeAsync(await _client.PostAsync($"/api/statement-import/{Id(failed)}/retry", null)))
            .Should().Be("StatementUpload.CannotRetry");
    }

    [Fact]
    public async Task ManyUploads_AreEachParsedOnce_WithTwoServers()
    {
        using var second = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(AddWorkerWithFakeAi));
        using var _ = second.CreateClient();
        _ai.Rows = [Row(5, "Coffee", 4.50m)];
        _ai.Delay = TimeSpan.FromMilliseconds(100);

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => PostAsync(PdfWith("COFFEE 4.50"))));
        foreach (var response in responses)
        {
            var upload = await WaitAsync(Id(await response.Content.ReadFromJsonAsync<JsonElement>()));
            upload.GetProperty("parsedTransactions").GetArrayLength().Should().Be(1);
        }

        _ai.Calls.Should().Be(20);
    }

    [Fact]
    public async Task CancellingWhileTheAiWorks_StaysCancelled()
    {
        _ai.Rows = [Row(5, "Coffee", 4.50m)];
        _ai.Delay = TimeSpan.FromSeconds(1);
        var id = Id(await (await PostAsync(PdfWith("COFFEE 4.50"))).Content.ReadFromJsonAsync<JsonElement>());
        await UntilAsync(() => Task.FromResult(_ai.Calls == 1));

        (await _client.PostAsync($"/api/statement-import/{id}/cancel", null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await Task.Delay(2000);

        var upload = await WaitAsync(id);
        upload.GetProperty("status").GetString().Should().Be("Cancelled");
        upload.GetProperty("parsedTransactions").GetArrayLength().Should().Be(0);
        (await TextAsync(upload)).Should().BeNull();
    }

    [Fact]
    public async Task OnlyTickedRows_AreImported_AsCorrected()
    {
        var upload = await UploadAndWaitAsync("x", [Row(5, "Cofee", 4.05m), Row(6, "Not mine", 99m)]);
        var rows = upload.GetProperty("parsedTransactions");

        var bad = await UpdateAsync(upload, new { parsedTransactionId = Id(rows[0]), amount = 0 });
        (await ErrorCodeAsync(bad)).Should().Be("ParsedTransaction.InvalidAmount");
        (await UpdateAsync(upload,
            new { parsedTransactionId = Id(rows[0]), description = "Coffee", amount = 4.50m, date = "2026-12-04T00:00:00Z" },
            new { parsedTransactionId = Id(rows[1]), isIncluded = false })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await ConfirmAsync(upload)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var ledger = await LedgerAsync(1);
        ledger[0].GetProperty("description").GetString().Should().Be("Coffee");
        ledger[0].GetProperty("amount").GetDecimal().Should().Be(4.50m);
        ledger[0].GetProperty("date").GetString().Should().StartWith("2026-12-04");
    }

    [Fact]
    public async Task ImportingNothing_IsRefused()
    {
        var upload = await UploadAndWaitAsync("x", [Row(5, "Coffee", 4.50m)]);
        await UpdateAsync(upload, new { parsedTransactionId = Id(upload.GetProperty("parsedTransactions")[0]), isIncluded = false });

        (await ErrorCodeAsync(await ConfirmAsync(upload))).Should().Be("StatementUpload.NoTransactions");
    }

    [Fact]
    public async Task SameStatementAgain_StartsUnticked_AndLikelyDuplicatesAreFlagged()
    {
        await ConfirmAsync(await UploadAndWaitAsync("x", [Row(5, "Coffee", 4.50m), Row(5, "Steam Games", 9.99m), Row(6, "Market", 52.10m)]));
        await LedgerAsync(3);

        var again = await UploadAndWaitAsync("x", [Row(5, "Coffee", 4.50m), Row(5, "Steamgames.com", 9.99m), Row(7, "MARKET #12", 52.10m), Row(8, "New", 1m)]);

        again.GetProperty("parsedTransactions").EnumerateArray()
            .Select(r => (
                r.GetProperty("description").GetString(),
                r.GetProperty("isIncluded").GetBoolean(),
                r.GetProperty("possibleDuplicate").ValueKind != JsonValueKind.Null))
            .Should().Equal(("Coffee", false, true), ("Steamgames.com", false, true), ("MARKET #12", true, true), ("New", true, false));
    }

    private static RawParsedTransaction Row(int day, string description, decimal amount)
        => new(new DateTime(2026, 12, day, 0, 0, 0, DateTimeKind.Utc), description, amount, "USD", "Groceries", null);

    private static Guid Id(JsonElement element) => element.GetProperty("id").GetGuid();

    private async Task<JsonElement> UploadAndWaitAsync(string text, List<RawParsedTransaction> rows, int leftOut = 0)
    {
        _ai.Rows = rows;
        _ai.LeftOut = leftOut;
        var response = await PostAsync(PdfWith(text));
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await WaitAsync(Id(await response.Content.ReadFromJsonAsync<JsonElement>()));
    }

    private async Task<JsonElement> WaitAsync(Guid id)
    {
        JsonElement upload = default;
        await UntilAsync(async () =>
        {
            upload = await _client.GetFromJsonAsync<JsonElement>($"/api/statement-import/{id}");
            return upload.GetProperty("status").GetString() != "Parsing";
        });
        return upload;
    }

    private async Task<List<JsonElement>> LedgerAsync(int count)
    {
        List<JsonElement> items = [];
        await UntilAsync(async () =>
        {
            var page = await _client.GetFromJsonAsync<JsonElement>("/api/spending/transactions?startDate=2026-12-01&endDate=2026-12-10");
            items = page.GetProperty("items").EnumerateArray().ToList();
            return items.Count >= count;
        });
        items.Should().HaveCount(count);
        return items;
    }

    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 200; i++)
        {
            if (await condition()) return;
            await Task.Delay(100);
        }
        throw new TimeoutException("Nothing happened in 20 seconds");
    }

    private Task<HttpResponseMessage> UpdateAsync(JsonElement upload, params object[] updates)
        => _client.PutAsJsonAsync($"/api/statement-import/{Id(upload)}/transactions", new { updates });

    private Task<HttpResponseMessage> ConfirmAsync(JsonElement upload)
        => _client.PostAsync($"/api/statement-import/{Id(upload)}/confirm", null);

    private async Task<string?> TextAsync(JsonElement upload)
    {
        using var scope = _app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<StatementImport.Infrastructure.Persistence.StatementImportDbContext>();
        return (await context.Set<StatementImport.Domain.Entities.StatementUpload>().FindAsync(Id(upload)))!.StatementText;
    }

    private async Task<HttpResponseMessage> PostAsync(byte[] pdf)
    {
        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "statement.pdf" } };
        return await _client.PostAsync("/api/statement-import/upload", form);
    }

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();
    }

    private static string[] StoredPdfs()
        => Directory.Exists("uploads") ? Directory.GetFiles("uploads", "*.pdf", SearchOption.AllDirectories) : [];

    private static byte[] PdfWith(string? text)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        if (text is not null)
            page.AddText(text, 12, new UglyToad.PdfPig.Core.PdfPoint(25, 700), font);
        return builder.Build();
    }

    private sealed class FakeParser : IStatementParsingService
    {
        private int _calls;

        public int Calls => _calls;
        public string? LastText { get; private set; }
        public List<RawParsedTransaction> Rows { get; set; } = [];
        public int LeftOut { get; set; }
        public List<ParsingProgress> Progress { get; set; } = [];
        public TimeSpan Delay { get; set; }
        public ConcurrentQueue<Error> Failures { get; } = new();

        public async Task<Result<ParsedStatement>> ParseStatementTextAsync(
            string statementText,
            List<CategoryInfo> availableCategories,
            Func<ParsingProgress, Task>? onProgress = null,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            LastText = statementText;
            foreach (var progress in Progress)
            {
                await Task.Delay(1100, cancellationToken); // Saved at most once a second
                await onProgress!(progress);
            }
            await Task.Delay(Delay, cancellationToken);
            return Failures.TryDequeue(out var error)
                ? Result.Failure<ParsedStatement>(error)
                : Result.Success(new ParsedStatement(Rows, LeftOut));
        }
    }
}
