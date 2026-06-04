using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;

namespace ProExam.Application.Exams.Interfaces;

public interface IExamService
{
    Task<Result<PagedResult<ExamListItemDto>>> GetPublishedExamsAsync(string? country, string? certificationType, int page, int pageSize, Guid? currentUserId = null);
    Task<Result<ExamDetailDto>> GetExamByIdAsync(Guid examId, Guid? currentUserId = null);
    Task<Result<ExamDto>> CreateExamAsync(CreateExamDto dto, Guid expertId);
    Task<Result<ExamDto>> UpdateExamAsync(Guid examId, CreateExamDto dto);
    Task<Result> PublishExamAsync(Guid examId);
    Task<Result> ArchiveExamAsync(Guid examId);
    Task<Result> DeleteExamAsync(Guid examId);
    Task<Result<PagedResult<AttemptSummaryDto>>> GetExamAttemptsAsync(Guid examId, string? status, int page, int pageSize);
}
