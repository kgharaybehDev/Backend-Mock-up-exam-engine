using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class QuestionRepository : BaseRepository<Question>, IQuestionRepository
{
    public QuestionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Question>> GetByTopicIdAsync(Guid topicId)
        => await _dbSet.Where(q => q.TopicId == topicId).ToListAsync();

    public async Task<IEnumerable<Question>> GetActiveByTopicIdAsync(Guid topicId)
        => await _dbSet.Where(q => q.TopicId == topicId && q.IsActive).ToListAsync();

    public async Task<List<Question>> GetByIdsAsync(List<Guid> ids)
        => await _dbSet.Where(q => ids.Contains(q.Id)).ToListAsync();
}
