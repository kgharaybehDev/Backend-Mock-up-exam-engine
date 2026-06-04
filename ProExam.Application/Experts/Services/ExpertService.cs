using ProExam.Application.Common.Models;
using ProExam.Application.Experts.DTOs;
using ProExam.Application.Experts.Interfaces;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Experts.Services;

public class ExpertService : IExpertService
{
    private readonly IExpertRepository _expertRepository;
    private readonly IUserRepository _userRepository;

    public ExpertService(IExpertRepository expertRepository, IUserRepository userRepository)
    {
        _expertRepository = expertRepository;
        _userRepository = userRepository;
    }

    public async Task<Result<PagedResult<ExpertDto>>> GetAllAsync(bool? isVerified, int page, int pageSize)
    {
        if (pageSize > 50) pageSize = 50;
        var all = await _expertRepository.GetAllAsync();
        var filtered = all.AsEnumerable();

        if (isVerified.HasValue)
            filtered = filtered.Where(e => e.IsVerified == isVerified.Value);

        var list = filtered.OrderByDescending(e => e.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = new List<ExpertDto>();
        foreach (var expert in items)
        {
            var user = await _userRepository.GetByIdAsync(expert.UserId);
            dtos.Add(MapToDto(expert, user?.Email));
        }

        return Result.Success(new PagedResult<ExpertDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<ExpertDto>> GetByIdAsync(Guid expertId)
    {
        var expert = await _expertRepository.GetByIdAsync(expertId);
        if (expert is null)
            return Result.Failure<ExpertDto>("Expert not found.");

        var user = await _userRepository.GetByIdAsync(expert.UserId);
        return Result.Success(MapToDto(expert, user?.Email));
    }

    public async Task<Result<ExpertDto>> GetByUserIdAsync(Guid userId)
    {
        var expert = await _expertRepository.GetByUserIdAsync(userId);
        if (expert is null)
            return Result.Failure<ExpertDto>("Expert profile not found.");

        var user = await _userRepository.GetByIdAsync(expert.UserId);
        return Result.Success(MapToDto(expert, user?.Email));
    }

    public async Task<Result> VerifyExpertAsync(Guid expertId)
    {
        var expert = await _expertRepository.GetByIdAsync(expertId);
        if (expert is null)
            return Result.Failure("Expert not found.");

        expert.IsVerified = true;
        _expertRepository.Update(expert);
        await _expertRepository.SaveChangesAsync();

        return Result.Success();
    }

    private static ExpertDto MapToDto(Domain.Entities.Expert expert, string? email)
    {
        return new ExpertDto
        {
            Id = expert.Id,
            UserId = expert.UserId,
            Email = email ?? string.Empty,
            ExpertiseAreas = expert.ExpertiseAreas,
            Qualifications = expert.Qualifications,
            IsVerified = expert.IsVerified,
            CreatedAt = expert.CreatedAt
        };
    }
}
