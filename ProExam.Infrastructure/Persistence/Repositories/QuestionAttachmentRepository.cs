using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using ProExam.Infrastructure.Persistence;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class QuestionAttachmentRepository : BaseRepository<QuestionAttachment>, IQuestionAttachmentRepository
{
    public QuestionAttachmentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<QuestionAttachment>> GetByQuestionIdAsync(Guid questionId)
        => await _dbSet.Where(qa => qa.QuestionId == questionId).ToListAsync();

    public async Task<IEnumerable<QuestionAttachment>> GetByQuestionIdsAsync(IEnumerable<Guid> questionIds)
        => await _dbSet.Where(qa => questionIds.Contains(qa.QuestionId)).ToListAsync();
}
