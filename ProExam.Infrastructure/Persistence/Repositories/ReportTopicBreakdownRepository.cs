using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class ReportTopicBreakdownRepository : BaseRepository<ReportTopicBreakdown>, IReportTopicBreakdownRepository
{
    public ReportTopicBreakdownRepository(ApplicationDbContext context) : base(context) { }

    public async Task<List<ReportTopicBreakdown>> GetByReportIdAsync(Guid reportId)
        => await _dbSet.Where(rtb => rtb.ReportId == reportId).ToListAsync();
}
