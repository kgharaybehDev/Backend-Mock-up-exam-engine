using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class TestBankConfiguration : IEntityTypeConfiguration<TestBank>
{
    public void Configure(EntityTypeBuilder<TestBank> builder)
    {
        builder.ToTable("test_bank");

        builder.HasKey(tb => tb.Id);

        builder.Property(tb => tb.Id).HasColumnName("id");
        builder.Property(tb => tb.Name).HasColumnName("name").IsRequired().HasMaxLength(200);
        builder.Property(tb => tb.Country).HasColumnName("country").IsRequired().HasMaxLength(100);
        builder.Property(tb => tb.CertificationType).HasColumnName("certification_type").IsRequired().HasMaxLength(100);
        builder.Property(tb => tb.Description).HasColumnName("description");
        builder.Property(tb => tb.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(tb => tb.CreatedBy).HasColumnName("created_by");
        builder.Property(tb => tb.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(tb => new { tb.Country, tb.CertificationType }).HasDatabaseName("idx_test_bank_country");
    }
}
