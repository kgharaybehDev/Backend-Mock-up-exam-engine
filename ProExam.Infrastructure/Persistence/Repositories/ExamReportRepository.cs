using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ExamReportRepository : BaseRepository<ExamReport>, IExamReportRepository
{
    public ExamReportRepository(ApplicationDbContext context) : base(context) { }

    public async Task<ExamReport?> GetByExamAttemptIdAsync(Guid examAttemptId)
        => await _dbSet.FirstOrDefaultAsync(er => er.ExamAttemptId == examAttemptId);
}
