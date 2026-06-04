using ProExam.Application.Common.Models;
using ProExam.Application.Experts.DTOs;

namespace ProExam.Application.Experts.Interfaces;

public interface IExpertService
{
    Task<Result<PagedResult<ExpertDto>>> GetAllAsync(bool? isVerified, int page, int pageSize);
    Task<Result<ExpertDto>> GetByIdAsync(Guid expertId);
    Task<Result<ExpertDto>> GetByUserIdAsync(Guid userId);
    Task<Result> VerifyExpertAsync(Guid expertId);
}
