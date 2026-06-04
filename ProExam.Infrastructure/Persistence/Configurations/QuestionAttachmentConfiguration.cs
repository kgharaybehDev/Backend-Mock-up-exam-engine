using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class QuestionAttachmentConfiguration : IEntityTypeConfiguration<QuestionAttachment>
{
    public void Configure(EntityTypeBuilder<QuestionAttachment> builder)
    {
        builder.ToTable("question_attachment", t => t.HasCheckConstraint("ck_attachment_file_type", "file_type IN ('Image', 'PDF', 'Video')"));

        builder.HasKey(qa => qa.Id);

        builder.Property(qa => qa.Id).HasColumnName("id");
        builder.Property(qa => qa.QuestionId).HasColumnName("question_id").IsRequired();
        builder.Property(qa => qa.FilePathUrl).HasColumnName("file_path_url").IsRequired().HasMaxLength(500);
        builder.Property(qa => qa.FileType).HasColumnName("file_type").IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(qa => qa.DisplayOrder).HasColumnName("display_order").IsRequired();
        builder.Property(qa => qa.AltText).HasColumnName("alt_text");
        builder.Property(qa => qa.LanguageCode).HasColumnName("language_code").HasMaxLength(10);

        builder.HasIndex(qa => qa.QuestionId).HasDatabaseName("idx_question_attachment_question");
    }
}
