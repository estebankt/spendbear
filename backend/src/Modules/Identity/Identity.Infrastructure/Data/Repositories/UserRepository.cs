using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpendBear.Infrastructure.Core.Data;

namespace Identity.Infrastructure.Data.Repositories;

public class UserRepository : BaseRepository<User>, IUserRepository
{
    public UserRepository(IdentityDbContext context) : base(context)
    {
    }

    public async Task<bool> TryAddAsync(User user, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(user, cancellationToken);
        try
        {
            await UnitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            Context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<User?> GetByAuth0IdAsync(string auth0Id, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(u => u.Auth0UserId == auth0Id, cancellationToken);
    }
}
