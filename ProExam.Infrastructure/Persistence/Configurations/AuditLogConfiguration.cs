using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_log");

        builder.HasKey(al => al.Id);

        builder.Property(al => al.Id).HasColumnName("id");
        builder.Property(al => al.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(al => al.ActionType).HasColumnName("action_type").IsRequired().HasMaxLength(100);
        builder.Property(al => al.EntityType).HasColumnName("entity_type").HasMaxLength(100);
        builder.Property(al => al.EntityId).HasColumnName("entity_id");
        builder.Property(al => al.OldValues).HasColumnName("old_values");
        builder.Property(al => al.NewValues).HasColumnName("new_values");
        builder.Property(al => al.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
        builder.Property(al => al.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(al => al.UserId).HasDatabaseName("idx_audit_log_user");
        builder.HasIndex(al => al.CreatedAt).HasDatabaseName("idx_audit_log_created_at");
    }
}
