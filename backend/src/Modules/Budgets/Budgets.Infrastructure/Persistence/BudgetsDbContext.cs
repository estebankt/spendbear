using Budgets.Domain.Entities;
using Budgets.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using SpendBear.Infrastructure.Core.Data;

namespace Budgets.Infrastructure.Persistence;

public sealed class BudgetsDbContext : BaseDbContext
{
    public BudgetsDbContext(DbContextOptions<BudgetsDbContext> options) : base(options)
    {
    }

    public DbSet<Budget> Budgets => Set<Budget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("budgets");
        modelBuilder.ApplyConfiguration(new BudgetConfiguration());
        base.OnModelCreating(modelBuilder);
    }
}
