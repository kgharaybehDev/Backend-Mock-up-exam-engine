using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;

namespace ProExam.Application.TestBanks.Interfaces;

public interface ITopicService
{
    Task<Result<IEnumerable<TopicDto>>> GetByTestBankIdAsync(Guid testBankId);
    Task<Result<TopicDto>> CreateAsync(Guid testBankId, CreateTopicDto dto);
    Task<Result<TopicDto>> UpdateAsync(Guid testBankId, Guid topicId, UpdateTopicDto dto);
    Task<Result> DeleteAsync(Guid testBankId, Guid topicId);
}
