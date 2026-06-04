using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ExamAttemptRepository : BaseRepository<ExamAttempt>, IExamAttemptRepository
{
    public ExamAttemptRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<ExamAttempt>> GetByCandidateIdAsync(Guid candidateId)
        => await _dbSet.Where(ea => ea.CandidateId == candidateId).ToListAsync();

    public async Task<IEnumerable<ExamAttempt>> GetByExamIdAsync(Guid examId)
        => await _dbSet.Where(ea => ea.ExamId == examId).ToListAsync();
}
