using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("topic");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id).HasColumnName("id");
        builder.Property(t => t.TestBankId).HasColumnName("test_bank_id").IsRequired();
        builder.Property(t => t.Name).HasColumnName("name").IsRequired().HasMaxLength(150);
        builder.Property(t => t.Description).HasColumnName("description");
        builder.Property(t => t.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(t => t.TotalQuestions).HasColumnName("total_questions").IsRequired();

        builder.HasIndex(t => t.TestBankId).HasDatabaseName("idx_topic_test_bank");
    }
}
