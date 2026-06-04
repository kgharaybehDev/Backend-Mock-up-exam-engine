using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class AttemptQuestionConfiguration : IEntityTypeConfiguration<AttemptQuestion>
{
    public void Configure(EntityTypeBuilder<AttemptQuestion> builder)
    {
        builder.ToTable("attempt_question");

        builder.HasKey(aq => aq.Id);

        builder.Property(aq => aq.Id).HasColumnName("id");
        builder.Property(aq => aq.ExamAttemptId).HasColumnName("exam_attempt_id").IsRequired();
        builder.Property(aq => aq.QuestionId).HasColumnName("question_id").IsRequired();
        builder.Property(aq => aq.CandidateAnswerId).HasColumnName("candidate_answer_id");
        builder.Property(aq => aq.OrderIndex).HasColumnName("order_index").IsRequired();
        builder.Property(aq => aq.TimeSpentSeconds).HasColumnName("time_spent_seconds").IsRequired();
        builder.Property(aq => aq.IsCorrect).HasColumnName("is_correct");
        builder.Property(aq => aq.IsFlagged).HasColumnName("is_flagged").IsRequired();

        builder.HasIndex(aq => aq.ExamAttemptId).HasDatabaseName("idx_attempt_question_attempt");
        builder.HasIndex(aq => aq.QuestionId).HasDatabaseName("idx_attempt_question_question");
    }
}
