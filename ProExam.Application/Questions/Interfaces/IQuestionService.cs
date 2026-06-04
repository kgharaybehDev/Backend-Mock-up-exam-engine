using ProExam.Application.Common.Models;
using ProExam.Application.Questions.DTOs;

namespace ProExam.Application.Questions.Interfaces;

public interface IQuestionService
{
    Task<Result<QuestionDto>> GetByIdAsync(Guid questionId);
    Task<Result<PagedResult<QuestionDto>>> GetByTopicIdAsync(Guid topicId, int? difficulty, int page, int pageSize, bool includeInactive, bool isAdmin);
    Task<Result<QuestionDto>> CreateAsync(CreateQuestionDto dto, Guid expertId);
    Task<Result<QuestionDto>> UpdateAsync(Guid questionId, CreateQuestionDto dto);
    Task<Result> SoftDeleteAsync(Guid questionId);
    Task<Result<QuestionAttachmentDto>> AddAttachmentAsync(Guid questionId, CreateAttachmentDto dto);
    Task<Result> RemoveAttachmentAsync(Guid questionId, Guid attachmentId);
}
