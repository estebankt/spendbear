using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SpendBear.SharedKernel;
using StatementImport.Application;
using StatementImport.Application.Abstractions;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace SpendBear.ApiTests;

/// <summary>Uploads real PDFs through the API. Only the call to OpenAI is replaced.</summary>
public class StatementUploadApiTests : ApiTestBase
{
    [Fact]
    public async Task Upload_ReadsThePdf_AndKeepsNoCopyOfIt()
    {
        string? textSentToAi = null;
        var filesBefore = StoredPdfs();

        var response = await UploadAsync(PdfWith("COFFEE SHOP 4.50"), text =>
        {
            textSentToAi = text;
            return Result.Success(new List<RawParsedTransaction>
            {
                new(new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc), "Coffee shop", 4.50m, "USD", "Groceries", "COFFEE SHOP 4.50")
            });
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        textSentToAi.Should().Contain("COFFEE SHOP 4.50");
        StoredPdfs().Should().BeEquivalentTo(filesBefore);
    }

    [Fact]
    public async Task Upload_PdfWithoutText_SaysSo()
        => (await ErrorCodeAsync(await UploadAsync(PdfWith(null)))).Should().Be("StatementImport.PdfHasNoText");

    [Fact]
    public async Task Upload_DamagedPdf_SaysSo()
        => (await ErrorCodeAsync(await UploadAsync([1, 2, 3]))).Should().Be("StatementImport.PdfExtractionFailed");

    [Fact]
    public async Task Upload_WhenAiFails_SaysSo()
    {
        var response = await UploadAsync(PdfWith("COFFEE SHOP 4.50"),
            _ => Result.Failure<List<RawParsedTransaction>>(StatementImportErrors.AiParsingFailed));

        (await ErrorCodeAsync(response)).Should().Be("StatementImport.AiParsingFailed");
    }

    private async Task<HttpResponseMessage> UploadAsync(
        byte[] pdf,
        Func<string, Result<List<RawParsedTransaction>>>? parse = null)
    {
        using var factory = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IStatementParsingService>(_ => new FakeParser(parse))));
        using var client = factory.CreateClient();

        var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "statement.pdf" } };
        var response = await client.PostAsync("/api/statement-import/upload", form);
        await response.Content.LoadIntoBufferAsync();
        return response;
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

    private sealed class FakeParser(Func<string, Result<List<RawParsedTransaction>>>? parse) : IStatementParsingService
    {
        public Task<Result<List<RawParsedTransaction>>> ParseStatementTextAsync(
            string statementText, List<CategoryInfo> availableCategories, CancellationToken cancellationToken = default)
            => Task.FromResult((parse ?? throw new InvalidOperationException("The AI should not be called"))(statementText));
    }
}
