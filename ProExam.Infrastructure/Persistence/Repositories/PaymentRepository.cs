using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class PaymentRepository : BaseRepository<Payment>, IPaymentRepository
{
    public PaymentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Payment>> GetByCandidateIdAsync(Guid candidateId)
        => await _dbSet.Where(p => p.CandidateId == candidateId).ToListAsync();
}
