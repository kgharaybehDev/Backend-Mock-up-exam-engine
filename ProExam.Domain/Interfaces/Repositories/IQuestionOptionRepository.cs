using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IQuestionOptionRepository : IBaseRepository<QuestionOption>
{
    Task<IEnumerable<QuestionOption>> GetByQuestionIdAsync(Guid questionId);
    Task<IEnumerable<QuestionOption>> GetByQuestionIdsAsync(IEnumerable<Guid> questionIds);
}
