using Microsoft.EntityFrameworkCore;
using Spending.Domain.Entities;
using Spending.Domain.Repositories;

namespace Spending.Infrastructure.Data.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly SpendingDbContext _context;

    public CategoryRepository(SpendingDbContext context)
    {
        _context = context;
    }

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Category?> GetByNameAsync(string name, Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            .FirstOrDefaultAsync(c => c.Name == name && (c.UserId == userId || c.IsSystemCategory), cancellationToken);
    }

    public Task<bool> IsNameTakenAsync(string name, Guid userId, Guid? exceptId = null, CancellationToken cancellationToken = default)
    {
        var lower = name.Trim().ToLowerInvariant();
        return _context.Set<Category>().AnyAsync(
            c => c.Name.ToLower() == lower && c.Id != exceptId && (c.UserId == userId || c.IsSystemCategory),
            cancellationToken);
    }

    public Task<int> CountForUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => _context.Set<Category>().CountAsync(c => !c.IsSystemCategory && c.UserId == userId, cancellationToken);

    public void Remove(Category category) => _context.Set<Category>().Remove(category);

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        await _context.Set<Category>().AddAsync(category, cancellationToken);
    }

    public async Task<List<Category>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Category>> GetSystemCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            .Where(c => c.IsSystemCategory)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Category>> GetAllAvailableCategoriesForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            // A built-in category that came later than the customer's own of that name stays hidden
            .Where(c => c.UserId == userId || (c.IsSystemCategory && !_context.Set<Category>().Any(
                own => own.UserId == userId && own.Name.ToLower() == c.Name.ToLower())))
            .OrderBy(c => c.IsSystemCategory ? 0 : 1)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsSystemCategoryNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Category>()
            .AnyAsync(c => c.IsSystemCategory && c.Name == name, cancellationToken);
    }
}
