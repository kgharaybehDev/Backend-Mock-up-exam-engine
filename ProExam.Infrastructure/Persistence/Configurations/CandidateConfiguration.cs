using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.ToTable("candidate");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(c => c.Specialization).HasColumnName("specialization").HasMaxLength(100);
        builder.Property(c => c.CertificationTarget).HasColumnName("certification_target").HasMaxLength(150);
        builder.Property(c => c.Country).HasColumnName("country").IsRequired().HasMaxLength(100);
        builder.Property(c => c.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(c => c.UserId).IsUnique().HasDatabaseName("idx_candidate_user");
    }
}
