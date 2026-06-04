using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IFeedbackRepository : IBaseRepository<Feedback>
{
    Task<IEnumerable<Feedback>> GetByQuestionIdAsync(Guid questionId);
}
