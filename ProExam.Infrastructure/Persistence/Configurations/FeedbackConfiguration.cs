using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> builder)
    {
        builder.ToTable("feedback");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id).HasColumnName("id");
        builder.Property(f => f.ExpertId).HasColumnName("expert_id").IsRequired();
        builder.Property(f => f.QuestionId).HasColumnName("question_id").IsRequired();
        builder.Property(f => f.Comment).HasColumnName("comment").IsRequired();
        builder.Property(f => f.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(f => f.ExpertId).HasDatabaseName("idx_feedback_expert");
        builder.HasIndex(f => f.QuestionId).HasDatabaseName("idx_feedback_question");
    }
}
