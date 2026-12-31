using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StatementImport.Domain.Entities;
using StatementImport.Domain.Enums;

namespace StatementImport.Infrastructure.Persistence.Configurations;

public class StatementUploadConfiguration : IEntityTypeConfiguration<StatementUpload>
{
    public void Configure(EntityTypeBuilder<StatementUpload> builder)
    {
        builder.ToTable("StatementUploads", "statement_import");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.UserId)
            .IsRequired();

        builder.Property(s => s.OriginalFileName)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(s => s.StoredFilePath)
            .HasMaxLength(1000);

        builder.Property(s => s.UploadedAt)
            .IsRequired();

        builder.Property(s => s.Status)
            .IsRequired();

        builder.Property(s => s.ErrorMessage)
            .HasMaxLength(2000);

        builder.HasMany(s => s.ParsedTransactions)
            .WithOne()
            .HasForeignKey(p => p.StatementUploadId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.UserId);

        // The rows the background worker looks for every second
        builder.HasIndex(s => s.NextParseAt)
            .HasFilter($"\"Status\" = {(int)ImportStatus.Parsing}");

        // PostgreSQL's xmin column: a save fails if someone else changed the row first, such as
        // the customer cancelling while the statement is parsed
        builder.Property<uint>("RowVersion")
            .IsRowVersion();

        builder.Metadata.FindNavigation(nameof(StatementUpload.ParsedTransactions))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}
