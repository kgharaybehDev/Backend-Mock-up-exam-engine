using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;

namespace ProExam.Application.TestBanks.Interfaces;

public interface ITestBankService
{
    Task<Result<PagedResult<TestBankDto>>> GetAllAsync(string? country, string? certificationType, int page, int pageSize);
    Task<Result<TestBankDto>> GetByIdAsync(Guid testBankId);
    Task<Result<IEnumerable<TopicDto>>> GetTopicsAsync(Guid testBankId);
    Task<Result<TestBankDto>> CreateAsync(CreateTestBankDto dto, Guid createdBy);
    Task<Result<TestBankDto>> UpdateAsync(Guid testBankId, UpdateTestBankDto dto);
    Task<Result> DeleteAsync(Guid testBankId);
}
