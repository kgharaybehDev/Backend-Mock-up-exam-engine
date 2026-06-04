using ProExam.Application.Candidates.DTOs;
using ProExam.Application.Common.Models;

namespace ProExam.Application.Candidates.Interfaces;

public interface ICandidateService
{
    Task<Result<CandidateDto>> GetProfileAsync(Guid userId);
    Task<Result<CandidateDto>> UpdateProfileAsync(Guid userId, UpdateCandidateDto dto);
    Task<Result<PagedResult<CandidateAttemptDto>>> GetAttemptsAsync(Guid userId, string? status, int page, int pageSize);
}
