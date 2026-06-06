using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class CandidateAnswerRepository : BaseRepository<CandidateAnswer>, ICandidateAnswerRepository
{
    public CandidateAnswerRepository(ApplicationDbContext context) : base(context) { }

    public async Task<List<CandidateAnswer>> GetByAttemptQuestionIdsAsync(List<Guid> attemptQuestionIds)
        => await _dbSet.Where(ca => attemptQuestionIds.Contains(ca.AttemptQuestionId)).ToListAsync();
}
