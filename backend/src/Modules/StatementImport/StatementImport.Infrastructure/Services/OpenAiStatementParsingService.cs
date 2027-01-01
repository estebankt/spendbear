using System.ClientModel;
using System.ClientModel.Primitives;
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
    public const string DefaultModel = "gpt-6-luna";

    /// <summary>For one attempt. StatementParsingWorker reserves a statement for longer than this.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(120);

    private readonly IConfiguration _configuration;
    private readonly ILogger<OpenAiStatementParsingService> _logger;

    public OpenAiStatementParsingService(
        IConfiguration configuration,
        ILogger<OpenAiStatementParsingService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<ParsedStatement>> ParseStatementTextAsync(
        string statementText,
        List<CategoryInfo> availableCategories,
        Func<ParsingProgress, Task>? onProgress = null,
        CancellationToken cancellationToken = default)
    {
        var model = _configuration["OpenAI:Model"] is { Length: > 0 } configured ? configured : DefaultModel;
        try
        {
            var apiKey = _configuration["OpenAI:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogCritical("Statement import is not possible: OpenAI:ApiKey is not set");
                return Result.Failure<ParsedStatement>(StatementImportErrors.ImportUnavailable);
            }

            var categoryNames = string.Join(", ", availableCategories.Select(c => $"\"{c.Name}\""));

            var systemPrompt = $"""
                You are a financial transaction parser. You will receive the text content of a credit card or bank statement. Extract ONLY individual charges: purchases, fees, taxes and interest.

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

                FEES, TAXES AND INTEREST, in any language, are transactions too, however small:
                - Include each one that was charged in this statement period and has its own line with its own amount, such as a late fee, an annual fee, a foreign transaction fee, a tax on a purchase, or interest charged on purchases. Return it separately, never added to the purchase.
                - If its line has no date, use the date of the purchase it belongs to. If there is none, use the statement's closing date.
                - Statements often repeat fees, taxes and interest in a summary. Return each one ONCE: skip totals, and skip a line in a summary if the same charge is already listed among the transactions.
                - Skip charges that are only explained or announced, such as interest rates and conditions, and lines with an amount of 0.00.
                - Skip interest that the bank paid to the customer.
                - Use the category "Taxes" for taxes and "Miscellaneous" for fees and interest.

                EXCLUDE all of the following — these are NOT transactions:
                - Payments, credits, refunds, balance transfers
                - "Total Purchases", "Total This Period", any subtotal or total line
                - "Previous Balance", "New Balance", "Closing Balance", "Opening Balance"
                - "Minimum Payment Due", "Payment Due Date"
                - "Total Fees", "Total Taxes", "Total Interest", "Fees Charged" or "Interest Charged" as a sum
                - "Credit Limit", "Available Credit", "Cash Advance Limit"
                - "Year-to-Date Totals", "YTD", any year-to-date summary
                - "Promotional Balance", "Deferred Interest"
                - "Account Number", "Statement Date", any header/footer metadata
                - Any line that is clearly a summary, aggregate, or informational row rather than an individual charge

                Return your response as a JSON object with a "transactions" array.
                """;

            var userPrompt = $"""
                Here is the credit card statement text:

                ---
                {statementText}
                ---

                Parse all transactions and return them as JSON.
                """;

            // ParseStatementHandler tries again itself, with pauses
            var clientOptions = new OpenAIClientOptions
            {
                NetworkTimeout = Timeout,
                RetryPolicy = new ClientRetryPolicy(maxRetries: 0)
            };
            // Only set to test against a stand-in for OpenAI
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

            // NetworkTimeout only limits the wait for the next part of the answer
            using var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeLimit.CancelAfter(Timeout);

            var answer = new AnswerProgress(statementText);
            ChatFinishReason? finishReason = null;
            await foreach (var update in client.CompleteChatStreamingAsync(messages, options, timeLimit.Token))
            {
                finishReason = update.FinishReason ?? finishReason;
                foreach (var part in update.ContentUpdate)
                {
                    if (answer.Append(part.Text) && onProgress is not null)
                        await onProgress(answer.Current);
                }
            }

            if (finishReason == ChatFinishReason.Length)
            {
                _logger.LogWarning("OpenAI's answer to {Length} characters of statement text was cut off", statementText.Length);
                return Result.Failure<ParsedStatement>(StatementImportErrors.StatementTooLong);
            }

            var parsed = AiAnswerReader.Read(
                answer.Text,
                statementText,
                DateTime.UtcNow);

            if (parsed.IsFailure)
                _logger.LogWarning("OpenAI's answer was unusable: {Code}", parsed.Error.Code);
            else if (parsed.Value.LeftOutRows > 0)
                _logger.LogWarning("Left out {Count} unusable rows of OpenAI's answer", parsed.Value.LeftOutRows);

            return parsed;
        }
        catch (ClientResultException ex) when (ex.Status is 400 or 401 or 403 or 404 || ex.Message.Contains("insufficient_quota"))
        {
            // Our setup is wrong: the key, a model that no longer exists, or no credit left. Trying again won't help.
            _logger.LogCritical(ex, "OpenAI refuses our requests with {Status}. Check OpenAI:ApiKey, OpenAI:Model ({Model}) and the credit", ex.Status, model);
            return Result.Failure<ParsedStatement>(StatementImportErrors.ImportUnavailable);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Failed to parse a statement with OpenAI");
            return Result.Failure<ParsedStatement>(StatementImportErrors.AiParsingFailed);
        }
    }
}
