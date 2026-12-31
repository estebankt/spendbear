using Spending.Domain.Entities;

namespace Spending.Domain.Repositories;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Category?> GetByNameAsync(string name, Guid userId, CancellationToken cancellationToken = default);
    /// <summary>A system category or the user's own, by name in upper or lower case.</summary>
    Task<bool> IsNameTakenAsync(string name, Guid userId, Guid? exceptId = null, CancellationToken cancellationToken = default);
    Task<int> CountForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    void Remove(Category category);
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    Task<List<Category>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<Category>> GetSystemCategoriesAsync(CancellationToken cancellationToken = default);
    Task<List<Category>> GetAllAvailableCategoriesForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsSystemCategoryNameAsync(string name, CancellationToken cancellationToken = default);
}
