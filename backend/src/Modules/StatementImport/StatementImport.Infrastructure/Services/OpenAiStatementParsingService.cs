using System.ClientModel;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI;
using OpenAI.Chat;
using SpendBear.SharedKernel;
using StatementImport.Application;
using StatementImport.Application.Abstractions;

namespace StatementImport.Infrastructure.Services;

public class OpenAiStatementParsingService : IStatementParsingService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenAiStatementParsingService> _logger;

    public OpenAiStatementParsingService(
        IConfiguration configuration,
        ILogger<OpenAiStatementParsingService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<List<RawParsedTransaction>>> ParseStatementTextAsync(
        string statementText,
        List<CategoryInfo> availableCategories,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogError("Statement import is not possible: OpenAI:ApiKey is not set");
                return Result.Failure<List<RawParsedTransaction>>(StatementImportErrors.AiParsingFailed);
            }

            var model = _configuration["OpenAI:Model"] ?? "gpt-4o-mini";

            var categoryNames = string.Join(", ", availableCategories.Select(c => $"\"{c.Name}\""));

            var systemPrompt = $"""
                You are a financial transaction parser. You will receive the text content of a credit card or bank statement. Extract ONLY individual purchase/charge transactions.

                For each transaction, return:
                - date: the transaction date in ISO 8601 format (YYYY-MM-DD)
                - description: a clean, concise merchant/description of the transaction
                - amount: the transaction amount as a positive decimal number
                - currency: the currency code (default USD if not specified)
                - suggestedCategoryName: MUST be one of the exact category names from the list below — copy the name verbatim
                - originalText: the original line(s) from the statement

                ALLOWED CATEGORIES (use EXACTLY one of these, verbatim):
                [{categoryNames}]

                IMPORTANT RULES:
                1. suggestedCategoryName MUST be one of the allowed categories listed above, spelled exactly as shown. Pick the closest match.
                2. Do NOT invent category names or use synonyms. If unsure, use "Miscellaneous" only as an absolute last resort.

                EXCLUDE all of the following — these are NOT transactions:
                - Payments, credits, refunds, balance transfers
                - "Total Purchases", "Total This Period", any subtotal or total line
                - "Previous Balance", "New Balance", "Closing Balance", "Opening Balance"
                - "Minimum Payment Due", "Payment Due Date"
                - "Finance Charge", "Interest Charge", "Interest Charged"
                - "Late Fee", "Annual Fee", "Membership Fee", "Over Limit Fee", "Return Check Fee"
                - "Credit Limit", "Available Credit", "Cash Advance Limit"
                - "Year-to-Date Totals", "YTD", any year-to-date summary
                - "Promotional Balance", "Deferred Interest"
                - "Account Number", "Statement Date", any header/footer metadata
                - Any line that is clearly a summary, aggregate, or informational row rather than an individual merchant charge

                Return your response as a JSON object with a "transactions" array.
                """;

            var userPrompt = $"""
                Here is the credit card statement text:

                ---
                {statementText}
                ---

                Parse all transactions and return them as JSON.
                """;

            // Only set to test against a stand-in for OpenAI
            var clientOptions = new OpenAIClientOptions();
            if (_configuration["OpenAI:Endpoint"] is { Length: > 0 } endpoint)
                clientOptions.Endpoint = new Uri(endpoint);

            var client = new ChatClient(model, new ApiKeyCredential(apiKey), clientOptions);

            var options = new ChatCompletionOptions
            {
                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat()
            };

            var messages = new List<ChatMessage>
            {
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            };

            var response = await client.CompleteChatAsync(messages, options, cancellationToken);

            var content = response.Value.Content[0].Text;
            _logger.LogDebug("OpenAI response received with {Length} characters", content.Length);

            var parsed = JsonSerializer.Deserialize<OpenAiResponse>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (parsed?.Transactions == null || parsed.Transactions.Count == 0)
            {
                _logger.LogWarning("OpenAI found no transactions in {Length} characters of statement text", statementText.Length);
                return Result.Failure<List<RawParsedTransaction>>(StatementImportErrors.NoTransactionsParsed);
            }

            var result = new List<RawParsedTransaction>();
            foreach (var t in parsed.Transactions)
            {
                if (!TryParseDate(t.Date, out var date))
                {
                    _logger.LogWarning("Skipping a transaction with an unparseable date");
                    continue;
                }

                result.Add(new RawParsedTransaction(
                    DateTime.SpecifyKind(date, DateTimeKind.Utc),
                    t.Description,
                    t.Amount,
                    t.Currency ?? "USD",
                    t.SuggestedCategoryName ?? string.Empty,
                    t.OriginalText
                ));
            }

            return Result.Success(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse statement with OpenAI");
            return Result.Failure<List<RawParsedTransaction>>(StatementImportErrors.AiParsingFailed);
        }
    }

    private sealed class OpenAiResponse
    {
        public List<OpenAiTransaction> Transactions { get; set; } = new();
    }

    private sealed class OpenAiTransaction
    {
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public string? SuggestedCategoryName { get; set; }
        public string? OriginalText { get; set; }
    }

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",
        "MM/dd/yyyy",
        "M/d/yyyy",
        "MM-dd-yyyy",
        "dd/MM/yyyy",
        "d/M/yyyy",
        "MMMM d, yyyy",
        "MMMM dd, yyyy",
        "MMM d, yyyy",
        "MMM dd, yyyy",
        "yyyy/MM/dd"
    ];

    private static bool TryParseDate(string? value, out DateTime result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return DateTime.TryParseExact(
            value.Trim(),
            DateFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out result);
    }
}
