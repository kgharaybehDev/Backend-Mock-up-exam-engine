using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IPaymentRepository : IBaseRepository<Payment>
{
    Task<IEnumerable<Payment>> GetByCandidateIdAsync(Guid candidateId);
}
