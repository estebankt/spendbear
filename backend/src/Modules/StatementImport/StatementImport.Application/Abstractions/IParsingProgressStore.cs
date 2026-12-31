namespace StatementImport.Application.Abstractions;

/// <param name="Percent">0 to 99. An estimate: how far into the statement the latest transaction is.</param>
public sealed record ParsingProgress(int TransactionsFound, int Percent);

/// <summary>
/// Kept apart from the upload: writing to that would look like a change by the customer, who may
/// have cancelled meanwhile, and throw the finished answer away.
/// </summary>
public interface IParsingProgressStore
{
    Task SaveAsync(Guid uploadId, ParsingProgress progress, CancellationToken cancellationToken);
    Task<ParsingProgress?> GetAsync(Guid uploadId, CancellationToken cancellationToken);
}
