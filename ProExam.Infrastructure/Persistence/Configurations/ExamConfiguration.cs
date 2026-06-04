using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.ToTable("exam", t =>
        {
            t.HasCheckConstraint("ck_exam_navigation_type", "navigation_type IN ('Free', 'Linear')");
            t.HasCheckConstraint("ck_exam_status", "status IN ('Draft', 'Published', 'Archived')");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.TestBankId).HasColumnName("test_bank_id").IsRequired();
        builder.Property(e => e.ExpertId).HasColumnName("expert_id").IsRequired();
        builder.Property(e => e.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).HasColumnName("description");
        builder.Property(e => e.Notes).HasColumnName("notes");
        builder.Property(e => e.DurationMinutes).HasColumnName("duration_minutes").IsRequired();
        builder.Property(e => e.PassScore).HasColumnName("pass_score").IsRequired();
        builder.Property(e => e.NavigationType).HasColumnName("navigation_type").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Status).HasColumnName("status").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Price).HasColumnName("price").IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(e => e.TestBankId).HasDatabaseName("idx_exam_test_bank");
        builder.HasIndex(e => e.ExpertId).HasDatabaseName("idx_exam_expert");
        builder.HasIndex(e => e.Status).HasDatabaseName("idx_exam_status");
    }
}
