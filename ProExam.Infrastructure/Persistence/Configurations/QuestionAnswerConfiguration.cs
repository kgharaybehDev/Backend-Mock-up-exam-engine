using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class QuestionAnswerConfiguration : IEntityTypeConfiguration<QuestionAnswer>
{
    public void Configure(EntityTypeBuilder<QuestionAnswer> builder)
    {
        builder.ToTable("question_answer");

        builder.HasKey(qa => qa.Id);

        builder.Property(qa => qa.Id).HasColumnName("id");
        builder.Property(qa => qa.QuestionId).HasColumnName("question_id").IsRequired();
        builder.Property(qa => qa.ExpertId).HasColumnName("expert_id").IsRequired();
        builder.Property(qa => qa.CorrectAnswer).HasColumnName("correct_answer").IsRequired().HasMaxLength(500);
        builder.Property(qa => qa.Explanation).HasColumnName("explanation");

        builder.HasIndex(qa => qa.QuestionId).HasDatabaseName("idx_question_answer_question");
    }
}
