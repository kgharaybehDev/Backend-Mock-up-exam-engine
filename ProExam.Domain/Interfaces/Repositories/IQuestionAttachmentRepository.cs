using ProExam.Domain.Entities;

namespace ProExam.Domain.Interfaces.Repositories;

public interface IQuestionAttachmentRepository : IBaseRepository<QuestionAttachment>
{
    Task<IEnumerable<QuestionAttachment>> GetByQuestionIdAsync(Guid questionId);
    Task<IEnumerable<QuestionAttachment>> GetByQuestionIdsAsync(IEnumerable<Guid> questionIds);
}
