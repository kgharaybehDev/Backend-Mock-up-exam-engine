using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;

namespace ProExam.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payment", t => t.HasCheckConstraint("ck_payment_status", "status IN ('Pending', 'Completed', 'Failed', 'Refunded')"));

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.CandidateId).HasColumnName("candidate_id").IsRequired();
        builder.Property(p => p.ExamId).HasColumnName("exam_id").IsRequired();
        builder.Property(p => p.CouponId).HasColumnName("coupon_id");
        builder.Property(p => p.Amount).HasColumnName("amount").IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(p => p.DiscountApplied).HasColumnName("discount_applied").HasColumnType("decimal(18,2)");
        builder.Property(p => p.Currency).HasColumnName("currency").IsRequired().HasMaxLength(3);
        builder.Property(p => p.Status).HasColumnName("status").IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.HyperpayId).HasColumnName("hyperpay_id").HasMaxLength(255);
        builder.Property(p => p.PaidAt).HasColumnName("paid_at");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(p => p.CandidateId).HasDatabaseName("idx_payment_candidate");
        builder.HasIndex(p => p.ExamId).HasDatabaseName("idx_payment_exam");
        builder.HasIndex(p => p.HyperpayId).HasDatabaseName("idx_payment_hyperpay");
    }
}
