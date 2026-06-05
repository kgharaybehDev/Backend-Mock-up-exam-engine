using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("question");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Id).HasColumnName("id");
        builder.Property(q => q.TopicId).HasColumnName("topic_id").IsRequired();
        builder.Property(q => q.ExpertId).HasColumnName("expert_id").IsRequired();
        builder.Property(q => q.Body).HasColumnName("body").IsRequired();
        builder.Property(q => q.QuestionType).HasColumnName("question_type").IsRequired().HasMaxLength(20);
        builder.Property(q => q.DifficultyLevel).HasColumnName("difficulty_level").IsRequired();
        builder.Property(q => q.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(q => q.CorrectAnswer).HasColumnName("correct_answer").IsRequired();
        builder.Property(q => q.Explanation).HasColumnName("explanation");
        builder.Property(q => q.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(q => q.TopicId).HasDatabaseName("idx_question_topic");
        builder.HasIndex(q => q.ExpertId).HasDatabaseName("idx_question_expert");

        builder.HasMany(q => q.Attachments)
            .WithOne()
            .HasForeignKey(a => a.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(q => q.Options)
            .WithOne()
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
