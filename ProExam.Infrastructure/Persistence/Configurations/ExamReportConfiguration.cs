using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ExamReportConfiguration : IEntityTypeConfiguration<ExamReport>
{
    public void Configure(EntityTypeBuilder<ExamReport> builder)
    {
        builder.ToTable("exam_report");

        builder.HasKey(er => er.Id);

        builder.Property(er => er.Id).HasColumnName("id");
        builder.Property(er => er.ExamAttemptId).HasColumnName("exam_attempt_id").IsRequired();
        builder.Property(er => er.CandidateId).HasColumnName("candidate_id").IsRequired();
        builder.Property(er => er.FlaggedQuestions).HasColumnName("flagged_questions");
        builder.Property(er => er.Recommendations).HasColumnName("recommendations");
        builder.Property(er => er.GeneratedAt).HasColumnName("generated_at").IsRequired();

        builder.HasIndex(er => er.ExamAttemptId).IsUnique().HasDatabaseName("idx_exam_report_attempt");
    }
}
