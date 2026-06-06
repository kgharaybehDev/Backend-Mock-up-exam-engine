using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class CandidateAnswerConfiguration : IEntityTypeConfiguration<CandidateAnswer>
{
    public void Configure(EntityTypeBuilder<CandidateAnswer> builder)
    {
        builder.ToTable("candidate_answer");

        builder.HasKey(ca => ca.Id);

        builder.Property(ca => ca.Id).HasColumnName("id");
        builder.Property(ca => ca.AttemptQuestionId).HasColumnName("attempt_question_id").IsRequired();
        builder.Property(ca => ca.AnswerText).HasColumnName("answer_text");
        builder.Property(ca => ca.IsCorrect).HasColumnName("is_correct").IsRequired();
        builder.Property(ca => ca.TimeSpentSeconds).HasColumnName("time_spent_seconds").IsRequired();
        builder.Property(ca => ca.SubmittedAt).HasColumnName("submitted_at").IsRequired();

        builder.HasIndex(ca => ca.AttemptQuestionId).HasDatabaseName("idx_candidate_answer_attempt_question");
    }
}
