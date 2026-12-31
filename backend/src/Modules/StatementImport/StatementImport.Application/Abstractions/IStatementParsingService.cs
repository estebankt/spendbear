using SpendBear.SharedKernel;

namespace StatementImport.Application.Abstractions;

public interface IStatementParsingService
{
    /// <summary>
    /// Asks the AI for the transactions in a statement. Fails with
    /// <see cref="StatementImportErrors.AiParsingFailed"/> only when trying again later may help.
    /// </summary>
    /// <param name="onProgress">Called for each transaction that the AI has written so far.</param>
    Task<Result<ParsedStatement>> ParseStatementTextAsync(
        string statementText,
        List<CategoryInfo> availableCategories,
        Func<ParsingProgress, Task>? onProgress = null,
        CancellationToken cancellationToken = default);
}

/// <param name="LeftOutRows">Rows in the AI's answer that were unusable.</param>
public sealed record ParsedStatement(List<RawParsedTransaction> Transactions, int LeftOutRows = 0);

/// <param name="NeedsCheck">The amount isn't in the statement's text.</param>
public sealed record RawParsedTransaction(
    DateTime Date,
    string Description,
    decimal Amount,
    string Currency,
    string SuggestedCategoryName,
    string? OriginalText,
    bool NeedsCheck = false
);

public sealed record CategoryInfo(Guid Id, string Name, string? Description);
