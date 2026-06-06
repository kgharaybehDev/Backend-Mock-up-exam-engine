using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.TestBanks.Services;

public class TestBankService : ITestBankService
{
    private readonly ITestBankRepository _testBankRepository;
    private readonly ITopicRepository _topicRepository;

    public TestBankService(ITestBankRepository testBankRepository, ITopicRepository topicRepository)
    {
        _testBankRepository = testBankRepository;
        _topicRepository = topicRepository;
    }

    public async Task<Result<PagedResult<TestBankDto>>> GetAllAsync(string? country, string? certificationType, int page, int pageSize)
    {
        var all = await _testBankRepository.GetAllAsync();

        var filtered = all.Where(tb => tb.IsActive);
        if (!string.IsNullOrWhiteSpace(country))
            filtered = filtered.Where(tb => tb.Country.Contains(country, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(certificationType))
            filtered = filtered.Where(tb => tb.CertificationType.Contains(certificationType, StringComparison.OrdinalIgnoreCase));

        var list = filtered.OrderBy(tb => tb.Name).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Result.Success(new PagedResult<TestBankDto>
        {
            Items = items.Select(tb => new TestBankDto
            {
                Id = tb.Id,
                Name = tb.Name,
                Country = tb.Country,
                CertificationType = tb.CertificationType,
                Description = tb.Description,
                IsActive = tb.IsActive,
                CreatedBy = tb.CreatedBy
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<TestBankDto>> GetByIdAsync(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure<TestBankDto>("Test bank not found.");

        return Result.Success(new TestBankDto
        {
            Id = testBank.Id,
            Name = testBank.Name,
            Country = testBank.Country,
            CertificationType = testBank.CertificationType,
            Description = testBank.Description,
            IsActive = testBank.IsActive,
            CreatedBy = testBank.CreatedBy
        });
    }

    public async Task<Result<IEnumerable<TopicDto>>> GetTopicsAsync(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure<IEnumerable<TopicDto>>("Test bank not found.");

        var topics = await _topicRepository.GetByTestBankIdAsync(testBankId);
        var result = topics.Where(t => t.IsActive).Select(t => new TopicDto
        {
            Id = t.Id,
            TestBankId = t.TestBankId,
            Name = t.Name,
            Description = t.Description,
            TotalQuestions = t.TotalQuestions,
            IsActive = t.IsActive
        });

        return Result.Success<IEnumerable<TopicDto>>(result);
    }

    public async Task<Result<TestBankDto>> CreateAsync(CreateTestBankDto dto, Guid createdBy)
    {
        var all = await _testBankRepository.GetAllAsync();
        if (all.Any(tb => tb.IsActive && tb.Country == dto.Country && tb.CertificationType == dto.CertificationType))
            return Result.Failure<TestBankDto>("A test bank for this country and certification type already exists.");

        var testBank = new TestBank
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Country = dto.Country,
            CertificationType = dto.CertificationType,
            Description = dto.Description,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _testBankRepository.AddAsync(testBank);
        await _testBankRepository.SaveChangesAsync();

        return Result.Success(new TestBankDto
        {
            Id = testBank.Id,
            Name = testBank.Name,
            Country = testBank.Country,
            CertificationType = testBank.CertificationType,
            Description = testBank.Description,
            IsActive = testBank.IsActive,
            CreatedBy = testBank.CreatedBy
        });
    }

    public async Task<Result<TestBankDto>> UpdateAsync(Guid testBankId, UpdateTestBankDto dto)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure<TestBankDto>("Test bank not found.");

        testBank.Name = dto.Name;
        testBank.Country = dto.Country;
        testBank.CertificationType = dto.CertificationType;
        testBank.Description = dto.Description;

        _testBankRepository.Update(testBank);
        await _testBankRepository.SaveChangesAsync();

        return Result.Success(new TestBankDto
        {
            Id = testBank.Id,
            Name = testBank.Name,
            Country = testBank.Country,
            CertificationType = testBank.CertificationType,
            Description = testBank.Description,
            IsActive = testBank.IsActive,
            CreatedBy = testBank.CreatedBy
        });
    }

    public async Task<Result> DeleteAsync(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure("Test bank not found.");

        testBank.IsActive = false;
        _testBankRepository.Update(testBank);
        await _testBankRepository.SaveChangesAsync();

        return Result.Success();
    }
}
