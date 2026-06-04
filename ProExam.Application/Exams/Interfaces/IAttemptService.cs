using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;

namespace ProExam.Application.Exams.Interfaces;

public interface IAttemptService
{
    Task<Result<AttemptStartDto>> StartExamAsync(Guid examId, Guid candidateId);
    Task<Result<AttemptResumeDto>> ResumeAttemptAsync(Guid attemptId, Guid candidateId);
    Task<Result> AutosaveAnswerAsync(Guid attemptId, Guid attemptQuestionId, Guid candidateId, string? answerText);
    Task<Result> FlagQuestionAsync(Guid attemptId, Guid attemptQuestionId, Guid candidateId, bool isFlagged);
    Task<Result<AttemptSubmitResultDto>> SubmitAttemptAsync(Guid attemptId, Guid candidateId, SubmitFinalDto dto);
    Task<Result> AbandonAttemptAsync(Guid attemptId);
}
