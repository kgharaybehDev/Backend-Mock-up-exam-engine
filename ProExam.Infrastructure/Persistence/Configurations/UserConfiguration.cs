using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("user", t => t.HasCheckConstraint("ck_user_account_status", "account_status IN ('Active', 'Disabled', 'Suspended')"));

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id).HasColumnName("id");
        builder.Property(u => u.Email).HasColumnName("email").IsRequired().HasMaxLength(255);
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired().HasMaxLength(255);
        builder.Property(u => u.FirstName).HasColumnName("first_name").IsRequired().HasMaxLength(100);
        builder.Property(u => u.LastName).HasColumnName("last_name").IsRequired().HasMaxLength(100);
        builder.Property(u => u.AccountStatus).HasColumnName("account_status").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(u => u.RoleId).HasColumnName("role_id").IsRequired();
        builder.Property(u => u.LastLogin).HasColumnName("last_login");
        builder.Property(u => u.LastLogout).HasColumnName("last_logout");
        builder.Property(u => u.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("idx_user_email");
        builder.HasIndex(u => u.RoleId).HasDatabaseName("idx_user_role");
        builder.HasIndex(u => u.AccountStatus).HasDatabaseName("idx_user_account_status");
    }
}
