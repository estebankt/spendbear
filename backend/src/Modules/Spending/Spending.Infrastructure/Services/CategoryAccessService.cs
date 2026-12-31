using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;
using Spending.Domain.Entities;
using Spending.Infrastructure.Data;

namespace Spending.Infrastructure.Services;

public sealed class CategoryAccessService : ICategoryAccessService
{
    private readonly SpendingDbContext _context;

    public CategoryAccessService(SpendingDbContext context)
    {
        _context = context;
    }

    public Task<bool> CanUseAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default)
        => _context.Set<Category>().AnyAsync(
            c => c.Id == categoryId && (c.IsSystemCategory || c.UserId == userId),
            cancellationToken);
}
