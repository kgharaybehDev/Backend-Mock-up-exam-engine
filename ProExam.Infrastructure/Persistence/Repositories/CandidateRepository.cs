using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class CandidateRepository : BaseRepository<Candidate>, ICandidateRepository
{
    public CandidateRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Candidate?> GetByUserIdAsync(Guid userId)
        => await _dbSet.FirstOrDefaultAsync(c => c.UserId == userId);
}
