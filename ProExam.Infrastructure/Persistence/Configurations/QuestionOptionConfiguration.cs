using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class QuestionOptionConfiguration : IEntityTypeConfiguration<QuestionOption>
{
    public void Configure(EntityTypeBuilder<QuestionOption> builder)
    {
        builder.ToTable("question_option");

        builder.HasKey(qo => qo.Id);

        builder.Property(qo => qo.Id).HasColumnName("id");
        builder.Property(qo => qo.QuestionId).HasColumnName("question_id").IsRequired();
        builder.Property(qo => qo.OptionLetter).HasColumnName("option_letter").IsRequired().HasMaxLength(5);
        builder.Property(qo => qo.OptionText).HasColumnName("option_text").IsRequired();
        builder.Property(qo => qo.IsCorrect).HasColumnName("is_correct").IsRequired();
        builder.Property(qo => qo.DisplayOrder).HasColumnName("display_order").IsRequired();

        builder.HasIndex(qo => qo.QuestionId).HasDatabaseName("idx_question_option_question");
    }
}
