using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ICandidateAnswerRepository : IBaseRepository<CandidateAnswer>
{
    Task<List<CandidateAnswer>> GetByAttemptQuestionIdsAsync(List<Guid> attemptQuestionIds);
}
