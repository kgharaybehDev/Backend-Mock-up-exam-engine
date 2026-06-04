using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ExamCompositionRepository : BaseRepository<ExamComposition>, IExamCompositionRepository
{
    public ExamCompositionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<ExamComposition>> GetByExamIdAsync(Guid examId)
        => await _dbSet.Where(ec => ec.ExamId == examId).OrderBy(ec => ec.QuestionCount).ToListAsync();
}
