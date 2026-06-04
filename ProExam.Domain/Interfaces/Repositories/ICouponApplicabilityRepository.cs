using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ICouponApplicabilityRepository : IBaseRepository<CouponApplicability>
{
    Task<IEnumerable<CouponApplicability>> GetByCouponIdAsync(Guid couponId);
}
