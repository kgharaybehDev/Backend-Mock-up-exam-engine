using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ITopicRepository : IBaseRepository<Topic>
{
    Task<IEnumerable<Topic>> GetByTestBankIdAsync(Guid testBankId);
}
