using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StatementImport.Domain.Entities;

namespace StatementImport.Infrastructure.Persistence.Configurations;

/// <summary>How far the AI is with one statement.</summary>
public sealed class ParsingProgressRow
{
    public Guid StatementUploadId { get; private set; }
    public int TransactionsFound { get; private set; }
    public int Percent { get; private set; }
}

public class ParsingProgressRowConfiguration : IEntityTypeConfiguration<ParsingProgressRow>
{
    public void Configure(EntityTypeBuilder<ParsingProgressRow> builder)
    {
        builder.ToTable("ParsingProgress", "statement_import");
        builder.HasKey(p => p.StatementUploadId);

        // Goes away with the upload, so also when the customer deletes their account
        builder.HasOne<StatementUpload>()
            .WithOne()
            .HasForeignKey<ParsingProgressRow>(p => p.StatementUploadId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
