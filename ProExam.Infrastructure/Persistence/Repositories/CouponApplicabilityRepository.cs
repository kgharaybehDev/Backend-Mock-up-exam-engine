using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class CouponApplicabilityRepository : BaseRepository<CouponApplicability>, ICouponApplicabilityRepository
{
    public CouponApplicabilityRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<CouponApplicability>> GetByCouponIdAsync(Guid couponId)
        => await _dbSet.Where(ca => ca.CouponId == couponId).ToListAsync();
}
