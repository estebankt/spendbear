using Microsoft.EntityFrameworkCore;
using SpendBear.Infrastructure.Core.Data;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;
using StatementImport.Domain.Repositories;

namespace StatementImport.Infrastructure.Persistence.Repositories;

public class StatementUploadRepository : BaseRepository<StatementUpload>, IStatementUploadRepository
{
    private readonly StatementImportDbContext _context;

    public StatementUploadRepository(StatementImportDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<StatementUpload?> GetByIdWithTransactionsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<StatementUpload>()
            .Include(s => s.ParsedTransactions)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Guid?> ClaimNextForParsingAsync(DateTime now, TimeSpan reserveFor, CancellationToken cancellationToken = default)
    {
        var claimed = await _context.Database.SqlQuery<Guid>($"""
            UPDATE statement_import."StatementUploads"
            SET "ParseAttempts" = "ParseAttempts" + 1, "NextParseAt" = {now + reserveFor}
            WHERE "Id" = (
                SELECT "Id" FROM statement_import."StatementUploads"
                WHERE "Status" = {(int)ImportStatus.Parsing} AND ("NextParseAt" IS NULL OR "NextParseAt" <= {now})
                ORDER BY "UploadedAt"
                LIMIT 1
                FOR UPDATE SKIP LOCKED)
            RETURNING "Id" AS "Value"
            """).ToListAsync(cancellationToken);

        return claimed.Count == 0 ? null : claimed[0];
    }

    public Task<int> DeleteTextOfFailedAsync(DateTime uploadedBefore, CancellationToken cancellationToken = default)
    {
        return _context.Set<StatementUpload>()
            .Where(s => s.Status == ImportStatus.Failed && s.StatementText != null && s.UploadedAt < uploadedBefore)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.StatementText, (string?)null), cancellationToken);
    }

    public async Task ReplaceCategoryAsync(
        Guid userId, Guid oldCategoryId, Guid newCategoryId, CancellationToken cancellationToken = default)
    {
        var rows = _context.Set<StatementUpload>().Where(s => s.UserId == userId).SelectMany(s => s.ParsedTransactions);

        await rows.Where(t => t.SuggestedCategoryId == oldCategoryId)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.SuggestedCategoryId, newCategoryId), cancellationToken);
        await rows.Where(t => t.ConfirmedCategoryId == oldCategoryId)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.ConfirmedCategoryId, newCategoryId), cancellationToken);
    }

    public Task<List<StatementUploadSummary>> GetSummariesAsync(Guid userId, CancellationToken cancellationToken = default)
        => _context.Set<StatementUpload>()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UploadedAt)
            .Select(s => new StatementUploadSummary(s.Id, s.OriginalFileName, s.UploadedAt, s.Status, s.ParsedTransactions.Count))
            .ToListAsync(cancellationToken);
}
