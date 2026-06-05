using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class QuestionOptionRepository : BaseRepository<QuestionOption>, IQuestionOptionRepository
{
    public QuestionOptionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<QuestionOption>> GetByQuestionIdAsync(Guid questionId)
        => await _dbSet.Where(qo => qo.QuestionId == questionId).OrderBy(qo => qo.DisplayOrder).ToListAsync();

    public async Task<IEnumerable<QuestionOption>> GetByQuestionIdsAsync(IEnumerable<Guid> questionIds)
        => await _dbSet.Where(qo => questionIds.Contains(qo.QuestionId)).OrderBy(qo => qo.DisplayOrder).ToListAsync();
}
