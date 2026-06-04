using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ICouponRepository : IBaseRepository<Coupon>
{
    Task<Coupon?> GetByCodeAsync(string code);
    Task<int> IncrementUsageAtomicAsync(Guid couponId);
}
