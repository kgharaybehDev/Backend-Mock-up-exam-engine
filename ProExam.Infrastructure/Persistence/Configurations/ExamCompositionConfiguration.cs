using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ExamCompositionConfiguration : IEntityTypeConfiguration<ExamComposition>
{
    public void Configure(EntityTypeBuilder<ExamComposition> builder)
    {
        builder.ToTable("exam_composition");

        builder.HasKey(ec => ec.Id);

        builder.Property(ec => ec.Id).HasColumnName("id");
        builder.Property(ec => ec.ExamId).HasColumnName("exam_id").IsRequired();
        builder.Property(ec => ec.TopicId).HasColumnName("topic_id").IsRequired();
        builder.Property(ec => ec.QuestionCount).HasColumnName("question_count").IsRequired();

        builder.HasIndex(ec => ec.ExamId).HasDatabaseName("idx_exam_composition_exam");
    }
}
