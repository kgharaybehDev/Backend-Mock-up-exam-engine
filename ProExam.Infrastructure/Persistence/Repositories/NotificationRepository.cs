using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class NotificationRepository : BaseRepository<Notification>, INotificationRepository
{
    public NotificationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId)
        => await _dbSet.Where(n => n.UserId == userId).OrderByDescending(n => n.SentAt).ToListAsync();
}
