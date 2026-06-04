using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class AttemptQuestionRepository : BaseRepository<AttemptQuestion>, IAttemptQuestionRepository
{
    public AttemptQuestionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<AttemptQuestion>> GetByExamAttemptIdAsync(Guid examAttemptId)
        => await _dbSet.Where(aq => aq.ExamAttemptId == examAttemptId).ToListAsync();
}
