using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class CouponApplicabilityConfiguration : IEntityTypeConfiguration<CouponApplicability>
{
    public void Configure(EntityTypeBuilder<CouponApplicability> builder)
    {
        builder.ToTable("coupon_applicability", t => t.HasCheckConstraint("ck_coupon_target_type", "target_type IN ('SiteWide', 'TestBank', 'Exam')"));

        builder.HasKey(ca => ca.Id);

        builder.Property(ca => ca.Id).HasColumnName("id");
        builder.Property(ca => ca.CouponId).HasColumnName("coupon_id").IsRequired();
        builder.Property(ca => ca.TargetType).HasColumnName("target_type").IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(ca => ca.TargetId).HasColumnName("target_id");

        builder.HasIndex(ca => ca.CouponId).HasDatabaseName("idx_coupon_applicability_coupon");
    }
}
