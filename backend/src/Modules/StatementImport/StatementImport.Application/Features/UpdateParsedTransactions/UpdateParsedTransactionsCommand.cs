using StatementImport.Domain.Entities;

namespace StatementImport.Application.Features.UpdateParsedTransactions;

public sealed record UpdateParsedTransactionsCommand(
    Guid UploadId,
    List<ParsedTransactionUpdate> Updates
);

public sealed record ParsedTransactionUpdate(Guid ParsedTransactionId, ParsedTransactionEdit Edit);
