using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notification", t => t.HasCheckConstraint("ck_notification_type", "type IN ('Result', 'Reminder', 'Marketing', 'System')"));

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id).HasColumnName("id");
        builder.Property(n => n.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(n => n.Type).HasColumnName("type").IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(n => n.Message).HasColumnName("message").IsRequired();
        builder.Property(n => n.IsRead).HasColumnName("is_read").IsRequired();
        builder.Property(n => n.ReadAt).HasColumnName("read_at");
        builder.Property(n => n.ClickedAt).HasColumnName("clicked_at");
        builder.Property(n => n.SentAt).HasColumnName("sent_at").IsRequired();

        builder.HasIndex(n => n.UserId).HasDatabaseName("idx_notification_user");
        builder.HasIndex(n => n.IsRead).HasDatabaseName("idx_notification_read");
    }
}
