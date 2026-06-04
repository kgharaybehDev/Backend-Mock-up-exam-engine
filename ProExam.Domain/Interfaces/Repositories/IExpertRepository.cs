using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IExpertRepository : IBaseRepository<Expert>
{
    Task<Expert?> GetByUserIdAsync(Guid userId);
}
