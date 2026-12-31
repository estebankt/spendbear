using Microsoft.EntityFrameworkCore;
using StatementImport.Application.Abstractions;
using StatementImport.Infrastructure.Persistence.Configurations;

namespace StatementImport.Infrastructure.Persistence.Repositories;

public sealed class ParsingProgressStore : IParsingProgressStore
{
    private readonly StatementImportDbContext _context;

    public ParsingProgressStore(StatementImportDbContext context)
    {
        _context = context;
    }

    // Does nothing when the upload was deleted meanwhile
    public Task SaveAsync(Guid uploadId, ParsingProgress progress, CancellationToken cancellationToken)
        => _context.Database.ExecuteSqlAsync($"""
            INSERT INTO statement_import."ParsingProgress" ("StatementUploadId", "TransactionsFound", "Percent")
            SELECT "Id", {progress.TransactionsFound}, {progress.Percent}
            FROM statement_import."StatementUploads" WHERE "Id" = {uploadId}
            ON CONFLICT ("StatementUploadId") DO UPDATE
            SET "TransactionsFound" = EXCLUDED."TransactionsFound", "Percent" = EXCLUDED."Percent"
            """, cancellationToken);

    public Task<ParsingProgress?> GetAsync(Guid uploadId, CancellationToken cancellationToken)
        => _context.Set<ParsingProgressRow>()
            .Where(p => p.StatementUploadId == uploadId)
            .Select(p => new ParsingProgress(p.TransactionsFound, p.Percent))
            .FirstOrDefaultAsync(cancellationToken);
}
