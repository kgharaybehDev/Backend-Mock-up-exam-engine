using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("coupon", t => t.HasCheckConstraint("ck_coupon_discount_type", "discount_type IN ('Percentage', 'FixedAmount')"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(c => c.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(c => c.Description).HasColumnName("description");
        builder.Property(c => c.DiscountType).HasColumnName("discount_type").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.DiscountValue).HasColumnName("discount_value").IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(c => c.MaxTotalUses).HasColumnName("max_total_uses").IsRequired();
        builder.Property(c => c.MaxUsesPerCandidate).HasColumnName("max_uses_per_candidate").IsRequired();
        builder.Property(c => c.CurrentUsageCount).HasColumnName("current_usage_count").IsRequired();
        builder.Property(c => c.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(c => c.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(c => c.Code).IsUnique().HasDatabaseName("idx_coupon_code");
    }
}
