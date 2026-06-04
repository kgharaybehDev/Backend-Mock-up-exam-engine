using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ICandidateRepository : IBaseRepository<Candidate>
{
    Task<Candidate?> GetByUserIdAsync(Guid userId);
}
