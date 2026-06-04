using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IExamRepository : IBaseRepository<Exam>
{
    Task<IEnumerable<Exam>> GetByTestBankIdAsync(Guid testBankId);
    Task<IEnumerable<Exam>> GetPublishedExamsAsync();
}
