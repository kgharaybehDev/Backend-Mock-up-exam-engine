using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IQuestionRepository : IBaseRepository<Question>
{
    Task<IEnumerable<Question>> GetByTopicIdAsync(Guid topicId);
    Task<IEnumerable<Question>> GetActiveByTopicIdAsync(Guid topicId);
    Task<List<Question>> GetByIdsAsync(List<Guid> ids);
}
