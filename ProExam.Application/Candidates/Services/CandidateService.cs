using ProExam.Application.Candidates.DTOs;
using ProExam.Application.Candidates.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Candidates.Services;

public class CandidateService : ICandidateService
{
    private readonly ICandidateRepository _candidateRepository;
    private readonly IUserRepository _userRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;

    public CandidateService(ICandidateRepository candidateRepository, IUserRepository userRepository, IExamAttemptRepository examAttemptRepository)
    {
        _candidateRepository = candidateRepository;
        _userRepository = userRepository;
        _examAttemptRepository = examAttemptRepository;
    }

    public async Task<Result<CandidateDto>> GetProfileAsync(Guid userId)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId);
        if (candidate is null)
            return Result.Failure<CandidateDto>("Candidate profile not found.");

        var user = await _userRepository.GetByIdAsync(candidate.UserId);

        return Result.Success(new CandidateDto
        {
            Id = candidate.Id,
            UserId = candidate.UserId,
            Email = user?.Email ?? string.Empty,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Specialization = candidate.Specialization,
            CertificationTarget = candidate.CertificationTarget,
            Country = candidate.Country,
            CreatedAt = candidate.CreatedAt
        });
    }

    public async Task<Result<CandidateDto>> UpdateProfileAsync(Guid userId, UpdateCandidateDto dto)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId);
        if (candidate is null)
            return Result.Failure<CandidateDto>("Candidate profile not found.");

        if (dto.Specialization is not null)
            candidate.Specialization = dto.Specialization;

        if (dto.CertificationTarget is not null)
            candidate.CertificationTarget = dto.CertificationTarget;

        if (dto.Country is not null)
            candidate.Country = dto.Country;

        _candidateRepository.Update(candidate);
        await _candidateRepository.SaveChangesAsync();

        var user = await _userRepository.GetByIdAsync(candidate.UserId);

        return Result.Success(new CandidateDto
        {
            Id = candidate.Id,
            UserId = candidate.UserId,
            Email = user?.Email ?? string.Empty,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Specialization = candidate.Specialization,
            CertificationTarget = candidate.CertificationTarget,
            Country = candidate.Country,
            CreatedAt = candidate.CreatedAt
        });
    }

    public async Task<Result<PagedResult<CandidateAttemptDto>>> GetAttemptsAsync(Guid userId, string? status, int page, int pageSize)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId);
        if (candidate is null)
            return Result.Failure<PagedResult<CandidateAttemptDto>>("Candidate profile not found.");

        var allAttempts = await _examAttemptRepository.GetByCandidateIdAsync(candidate.Id);

        var filtered = allAttempts.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<Domain.Enums.AttemptStatus>(status, true, out var parsedStatus))
            filtered = filtered.Where(ea => ea.Status == parsedStatus);

        var list = filtered.OrderByDescending(ea => ea.StartedAt).ToList();

        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Result.Success(new PagedResult<CandidateAttemptDto>
        {
            Items = items.Select(ea => new CandidateAttemptDto
            {
                AttemptId = ea.Id,
                ExamId = ea.ExamId,
                ExamTitle = string.Empty,
                Score = ea.Score,
                Passed = ea.Passed,
                Status = ea.Status.ToString(),
                StartedAt = ea.StartedAt,
                CompletedAt = ea.CompletedAt,
                HasReport = false
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }
}
