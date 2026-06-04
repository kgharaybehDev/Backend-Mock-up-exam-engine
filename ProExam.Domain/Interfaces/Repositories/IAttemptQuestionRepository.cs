using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IAttemptQuestionRepository : IBaseRepository<AttemptQuestion>
{
    Task<IEnumerable<AttemptQuestion>> GetByExamAttemptIdAsync(Guid examAttemptId);
}
