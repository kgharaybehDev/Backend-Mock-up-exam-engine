using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class CouponRepository : BaseRepository<Coupon>, ICouponRepository
{
    public CouponRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Coupon?> GetByCodeAsync(string code)
        => await _dbSet.FirstOrDefaultAsync(c => c.Code == code);

    public async Task<int> IncrementUsageAtomicAsync(Guid couponId)
    {
        var rows = await _context.Database.ExecuteSqlRawAsync(
            "UPDATE coupon SET current_usage_count = current_usage_count + 1 " +
            "WHERE id = {0} AND current_usage_count < max_total_uses",
            couponId);

        return rows;
    }
}
