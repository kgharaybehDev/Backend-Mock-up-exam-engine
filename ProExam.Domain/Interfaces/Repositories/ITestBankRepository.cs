using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface ITestBankRepository : IBaseRepository<TestBank>
{
    Task<IEnumerable<TestBank>> GetByCountryAsync(string country);
}
