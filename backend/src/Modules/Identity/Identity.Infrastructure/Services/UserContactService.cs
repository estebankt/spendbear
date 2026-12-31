using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SpendBear.SharedKernel;

namespace Identity.Infrastructure.Services;

public sealed class UserContactService : IUserContactService
{
    private readonly IdentityDbContext _dbContext;

    public UserContactService(IdentityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string?> GetEmailAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<User>()
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
