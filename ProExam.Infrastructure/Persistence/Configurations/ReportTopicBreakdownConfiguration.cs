using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class ReportTopicBreakdownConfiguration : IEntityTypeConfiguration<ReportTopicBreakdown>
{
    public void Configure(EntityTypeBuilder<ReportTopicBreakdown> builder)
    {
        builder.ToTable("report_topic_breakdown");

        builder.HasKey(rtb => rtb.Id);

        builder.Property(rtb => rtb.Id).HasColumnName("id");
        builder.Property(rtb => rtb.ReportId).HasColumnName("report_id").IsRequired();
        builder.Property(rtb => rtb.TopicId).HasColumnName("topic_id").IsRequired();
        builder.Property(rtb => rtb.CorrectCount).HasColumnName("correct_count").IsRequired();
        builder.Property(rtb => rtb.IncorrectCount).HasColumnName("incorrect_count").IsRequired();
        builder.Property(rtb => rtb.ScorePercent).HasColumnName("score_percent").IsRequired().HasColumnType("decimal(5,2)");
        builder.Property(rtb => rtb.TimeSpentSeconds).HasColumnName("time_spent_seconds").IsRequired();

        builder.HasIndex(rtb => rtb.ReportId).HasDatabaseName("idx_report_topic_breakdown_report");
    }
}
