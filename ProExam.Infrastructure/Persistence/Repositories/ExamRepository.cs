using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ExamRepository : BaseRepository<Exam>, IExamRepository
{
    public ExamRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Exam>> GetByTestBankIdAsync(Guid testBankId)
        => await _dbSet.Where(e => e.TestBankId == testBankId).ToListAsync();

    public async Task<IEnumerable<Exam>> GetPublishedExamsAsync()
        => await _dbSet.Where(e => e.Status == Domain.Enums.ExamStatus.Published).ToListAsync();
}
