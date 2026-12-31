using Budgets.Domain.Entities;
using Budgets.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Budgets.Infrastructure.Persistence.Configurations;

public sealed class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.ToTable("Budgets");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Id)
            .ValueGeneratedNever();

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(b => b.Currency)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(b => b.Period)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(b => b.StartDate)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(b => b.EndDate)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(b => b.UserId)
            .IsRequired();

        builder.Property(b => b.CategoryId)
            .IsRequired(false);

        builder.Property(b => b.CurrentSpent)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(b => b.WarningThreshold)
            .IsRequired()
            .HasColumnType("decimal(5,2)");

        // Empty means only the warning threshold, as for budgets saved before this column existed
        builder.PrimitiveCollection<List<decimal>>("_alertLevels")
            .HasColumnName("AlertLevels")
            .IsRequired()
            .HasDefaultValueSql("'{}'");
        builder.Ignore(b => b.AlertLevels);

        builder.Property(b => b.AlertedLevel)
            .HasColumnType("decimal(5,2)");

        builder.Property(b => b.IsPaused)
            .HasDefaultValue(false);

        builder.Property(b => b.IsExceeded)
            .IsRequired();

        builder.Property(b => b.WarningTriggered)
            .IsRequired();

        builder.Property(b => b.SeriesId)
            .IsRequired();

        builder.Property(b => b.AnchorDate)
            .IsRequired()
            .HasColumnType("timestamptz");

        builder.Property(b => b.IsLatestPeriod)
            .IsRequired();

        builder.Property(b => b.SpentCalculatedAt)
            .HasColumnType("timestamptz");

        // PostgreSQL's row version (xmin). Saving fails if someone else changed the row first,
        // so two servers can't renew the same budget or overwrite each other's totals.
        builder.Property<uint>("RowVersion")
            .IsRowVersion();

        // Indexes for query performance
        builder.HasIndex(b => b.UserId);
        builder.HasIndex(b => new { b.UserId, b.StartDate, b.EndDate });
        builder.HasIndex(b => new { b.UserId, b.CategoryId });

        builder.HasIndex(b => new { b.SeriesId, b.StartDate });
        builder.HasIndex(b => b.EndDate)
            .HasFilter("\"IsLatestPeriod\"")
            .HasDatabaseName("IX_Budgets_DueForRenewal");

        // Ignore domain events and computed properties
        builder.Ignore(b => b.DomainEvents);
        builder.Ignore(b => b.RemainingAmount);
        builder.Ignore(b => b.PercentageUsed);
    }
}
