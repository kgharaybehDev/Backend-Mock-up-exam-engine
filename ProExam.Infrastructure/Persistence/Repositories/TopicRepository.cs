using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class TopicRepository : BaseRepository<Topic>, ITopicRepository
{
    public TopicRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Topic>> GetByTestBankIdAsync(Guid testBankId)
        => await _dbSet.Where(t => t.TestBankId == testBankId).ToListAsync();
}
