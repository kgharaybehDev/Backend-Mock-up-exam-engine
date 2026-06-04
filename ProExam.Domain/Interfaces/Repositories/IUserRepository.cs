using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IUserRepository : IBaseRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetByRoleIdAsync(int roleId);
}
