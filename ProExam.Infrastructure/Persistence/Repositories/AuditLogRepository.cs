using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class AuditLogRepository : BaseRepository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId)
        => await _dbSet.Where(al => al.UserId == userId).OrderByDescending(al => al.CreatedAt).ToListAsync();

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(string entityType, Guid entityId)
        => await _dbSet.Where(al => al.EntityType == entityType && al.EntityId == entityId).OrderByDescending(al => al.CreatedAt).ToListAsync();
}
