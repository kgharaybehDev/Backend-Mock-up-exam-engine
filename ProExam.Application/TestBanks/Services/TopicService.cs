using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.TestBanks.Services;

public class TopicService : ITopicService
{
    private readonly ITopicRepository _topicRepository;
    private readonly ITestBankRepository _testBankRepository;

    public TopicService(ITopicRepository topicRepository, ITestBankRepository testBankRepository)
    {
        _topicRepository = topicRepository;
        _testBankRepository = testBankRepository;
    }

    public async Task<Result<IEnumerable<TopicDto>>> GetByTestBankIdAsync(Guid testBankId)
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
            TotalQuestions = t.TotalQuestions
        });

        return Result.Success<IEnumerable<TopicDto>>(result);
    }

    public async Task<Result<TopicDto>> CreateAsync(Guid testBankId, CreateTopicDto dto)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure<TopicDto>("Test bank not found.");

        var existing = await _topicRepository.GetByTestBankIdAsync(testBankId);
        if (existing.Any(t => t.Name.Equals(dto.Name, StringComparison.OrdinalIgnoreCase)))
            return Result.Failure<TopicDto>("A topic with this name already exists in this test bank.");

        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            TestBankId = testBankId,
            Name = dto.Name,
            Description = dto.Description,
            TotalQuestions = 0
        };

        await _topicRepository.AddAsync(topic);
        await _topicRepository.SaveChangesAsync();

        return Result.Success(new TopicDto
        {
            Id = topic.Id,
            TestBankId = topic.TestBankId,
            Name = topic.Name,
            Description = topic.Description,
            TotalQuestions = topic.TotalQuestions
        });
    }

    public async Task<Result<TopicDto>> UpdateAsync(Guid testBankId, Guid topicId, UpdateTopicDto dto)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure<TopicDto>("Test bank not found.");

        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null || topic.TestBankId != testBankId || !topic.IsActive)
            return Result.Failure<TopicDto>("Topic not found.");

        var existing = await _topicRepository.GetByTestBankIdAsync(testBankId);
        if (existing.Any(t => t.Name.Equals(dto.Name, StringComparison.OrdinalIgnoreCase) && t.Id != topicId))
            return Result.Failure<TopicDto>("A topic with this name already exists in this test bank.");

        topic.Name = dto.Name;
        topic.Description = dto.Description;

        _topicRepository.Update(topic);
        await _topicRepository.SaveChangesAsync();

        return Result.Success(new TopicDto
        {
            Id = topic.Id,
            TestBankId = topic.TestBankId,
            Name = topic.Name,
            Description = topic.Description,
            TotalQuestions = topic.TotalQuestions
        });
    }

    public async Task<Result> DeleteAsync(Guid testBankId, Guid topicId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null || !testBank.IsActive)
            return Result.Failure("Test bank not found.");

        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null || topic.TestBankId != testBankId || !topic.IsActive)
            return Result.Failure("Topic not found.");

        topic.IsActive = false;
        _topicRepository.Update(topic);
        await _topicRepository.SaveChangesAsync();

        return Result.Success();
    }
}
