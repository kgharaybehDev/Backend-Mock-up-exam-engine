using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IExamAttemptRepository : IBaseRepository<ExamAttempt>
{
    Task<IEnumerable<ExamAttempt>> GetByCandidateIdAsync(Guid candidateId);
    Task<IEnumerable<ExamAttempt>> GetByExamIdAsync(Guid examId);
}
