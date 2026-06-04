using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ExpertRepository : BaseRepository<Expert>, IExpertRepository
{
    public ExpertRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Expert?> GetByUserIdAsync(Guid userId)
        => await _dbSet.FirstOrDefaultAsync(e => e.UserId == userId);
}
