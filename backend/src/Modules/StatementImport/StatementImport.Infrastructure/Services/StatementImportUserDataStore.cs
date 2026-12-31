using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using StatementImport.Domain.Entities;
using StatementImport.Infrastructure.Persistence;

namespace StatementImport.Infrastructure.Services;

public sealed class StatementImportUserDataStore : IUserDataStore
{
    private readonly StatementImportDbContext _context;

    public StatementImportUserDataStore(StatementImportDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyDictionary<string, object>> ExportAsync(Guid userId, CancellationToken cancellationToken)
    {
        var uploads = await _context.Set<StatementUpload>().AsNoTracking()
            .Include(u => u.ParsedTransactions)
            .Where(u => u.UserId == userId)
            .OrderBy(u => u.UploadedAt)
            .ToListAsync(cancellationToken);

        return new Dictionary<string, object>
        {
            ["statementImports"] = uploads.Select(u => new
            {
                u.Id,
                u.OriginalFileName,
                u.UploadedAt,
                u.Status,
                u.StatementText,
                Transactions = u.ParsedTransactions.Select(t => new
                {
                    Date = DateOnly.FromDateTime(t.Date),
                    t.Description,
                    t.Amount,
                    t.Currency,
                    CategoryId = t.EffectiveCategoryId,
                    t.OriginalText
                }).ToList()
            }).ToList()
        };
    }


    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        // The database deletes the parsed rows with their upload
        await _context.Set<StatementUpload>().Where(u => u.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }
}
