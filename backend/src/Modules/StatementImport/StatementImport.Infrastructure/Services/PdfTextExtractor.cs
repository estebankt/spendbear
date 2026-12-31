using System.Text;
using Microsoft.Extensions.Logging;
using SpendBear.SharedKernel;
using StatementImport.Application;
using StatementImport.Application.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace StatementImport.Infrastructure.Services;

public class PdfTextExtractor : IPdfTextExtractor
{
    private readonly ILogger<PdfTextExtractor> _logger;

    public PdfTextExtractor(ILogger<PdfTextExtractor> logger)
    {
        _logger = logger;
    }

    public Task<Result<string>> ExtractTextAsync(Stream pdfStream, CancellationToken cancellationToken = default)
    {
        try
        {
            using var document = PdfDocument.Open(pdfStream);
            var sb = new StringBuilder();

            foreach (var page in document.GetPages())
            {
                sb.AppendLine(page.Text);
            }

            var text = sb.ToString();

            if (string.IsNullOrWhiteSpace(text))
            {
                _logger.LogWarning("Statement PDF with {PageCount} pages has no text", document.NumberOfPages);
                return Task.FromResult(Result.Failure<string>(StatementImportErrors.PdfHasNoText));
            }

            return Task.FromResult(Result.Success(text));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read a statement PDF");
            return Task.FromResult(Result.Failure<string>(StatementImportErrors.PdfExtractionFailed));
        }
    }
}
