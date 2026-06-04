using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IExamCompositionRepository : IBaseRepository<ExamComposition>
{
    Task<IEnumerable<ExamComposition>> GetByExamIdAsync(Guid examId);
}
