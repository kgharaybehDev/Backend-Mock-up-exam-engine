using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ExpertConfiguration : IEntityTypeConfiguration<Expert>
{
    public void Configure(EntityTypeBuilder<Expert> builder)
    {
        builder.ToTable("expert");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(e => e.ExpertiseAreas).HasColumnName("expertise_areas");
        builder.Property(e => e.Qualifications).HasColumnName("qualifications");
        builder.Property(e => e.IsVerified).HasColumnName("is_verified").IsRequired();
        builder.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(e => e.UserId).IsUnique().HasDatabaseName("idx_expert_user");
    }
}
