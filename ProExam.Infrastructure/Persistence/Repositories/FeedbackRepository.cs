using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class FeedbackRepository : BaseRepository<Feedback>, IFeedbackRepository
{
    public FeedbackRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Feedback>> GetByQuestionIdAsync(Guid questionId)
        => await _dbSet.Where(f => f.QuestionId == questionId).ToListAsync();
}
