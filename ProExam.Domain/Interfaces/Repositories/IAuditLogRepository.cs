using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IAuditLogRepository : IBaseRepository<AuditLog>
{
    Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, Guid entityId);
}
