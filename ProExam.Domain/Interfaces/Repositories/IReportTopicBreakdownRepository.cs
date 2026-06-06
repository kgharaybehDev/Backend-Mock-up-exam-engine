using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IReportTopicBreakdownRepository : IBaseRepository<ReportTopicBreakdown>
{
    Task<List<ReportTopicBreakdown>> GetByReportIdAsync(Guid reportId);
}
