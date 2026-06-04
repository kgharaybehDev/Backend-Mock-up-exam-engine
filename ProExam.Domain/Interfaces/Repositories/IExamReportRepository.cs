using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IExamReportRepository : IBaseRepository<ExamReport>
{
    Task<ExamReport?> GetByExamAttemptIdAsync(Guid examAttemptId);
}
