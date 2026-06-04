using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ExamAttemptConfiguration : IEntityTypeConfiguration<ExamAttempt>
{
    public void Configure(EntityTypeBuilder<ExamAttempt> builder)
    {
        builder.ToTable("exam_attempt", t => t.HasCheckConstraint("ck_exam_attempt_status", "status IN ('InProgress', 'Completed', 'Abandoned')"));

        builder.HasKey(ea => ea.Id);

        builder.Property(ea => ea.Id).HasColumnName("id");
        builder.Property(ea => ea.CandidateId).HasColumnName("candidate_id").IsRequired();
        builder.Property(ea => ea.ExamId).HasColumnName("exam_id").IsRequired();
        builder.Property(ea => ea.Score).HasColumnName("score");
        builder.Property(ea => ea.Passed).HasColumnName("passed");
        builder.Property(ea => ea.TotalTimeSeconds).HasColumnName("total_time_seconds");
        builder.Property(ea => ea.Status).HasColumnName("status").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(ea => ea.StartedAt).HasColumnName("started_at").IsRequired();
        builder.Property(ea => ea.CompletedAt).HasColumnName("completed_at");

        builder.HasIndex(ea => ea.CandidateId).HasDatabaseName("idx_exam_attempt_candidate");
        builder.HasIndex(ea => ea.ExamId).HasDatabaseName("idx_exam_attempt_exam");
    }
}
