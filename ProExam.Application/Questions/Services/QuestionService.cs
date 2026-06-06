using Ganss.Xss;
using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Questions.DTOs;
using ProExam.Application.Questions.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Questions.Services;

public class QuestionService : IQuestionService
{
    private readonly IQuestionRepository _questionRepository;
    private readonly IQuestionAttachmentRepository _attachmentRepository;
    private readonly IQuestionOptionRepository _optionRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IDateTimeService _dateTimeService;
    private readonly HtmlSanitizer _sanitizer;

    public QuestionService(
        IQuestionRepository questionRepository,
        IQuestionAttachmentRepository attachmentRepository,
        IQuestionOptionRepository optionRepository,
        ITopicRepository topicRepository,
        IDateTimeService dateTimeService)
    {
        _questionRepository = questionRepository;
        _attachmentRepository = attachmentRepository;
        _optionRepository = optionRepository;
        _topicRepository = topicRepository;
        _dateTimeService = dateTimeService;
        _sanitizer = new HtmlSanitizer();
    }

    private string Sanitize(string? html) => _sanitizer.Sanitize(html ?? string.Empty);

    private static QuestionOptionDto MapOption(QuestionOption o) => new()
    {
        Id = o.Id,
        OptionLetter = o.OptionLetter,
        OptionText = o.OptionText,
        IsCorrect = o.IsCorrect,
        DisplayOrder = o.DisplayOrder
    };

    public async Task<Result<QuestionDto>> GetByIdAsync(Guid questionId)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            return Result.Failure<QuestionDto>("Question not found.");

        var topic = await _topicRepository.GetByIdAsync(question.TopicId);
        var options = await _optionRepository.GetByQuestionIdAsync(questionId);

        return Result.Success(new QuestionDto
        {
            Id = question.Id,
            TopicId = question.TopicId,
            TopicName = topic?.Name ?? string.Empty,
            Body = question.Body,
            DifficultyLevel = question.DifficultyLevel,
            IsActive = question.IsActive,
            CorrectAnswer = question.CorrectAnswer,
            Explanation = question.Explanation,
            Options = options.Select(MapOption).ToList(),
            Attachments = question.Attachments?.Select(a => new QuestionAttachmentDto
            {
                Id = a.Id,
                FilePathUrl = a.FilePathUrl,
                FileType = a.FileType,
                DisplayOrder = a.DisplayOrder,
                AltText = a.AltText,
                LanguageCode = a.LanguageCode
            }).ToList() ?? new()
        });
    }

    public async Task<Result<PagedResult<QuestionDto>>> GetByTopicIdAsync(Guid topicId, int? difficulty, int page, int pageSize, bool includeInactive, bool isAdmin)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            return Result.Failure<PagedResult<QuestionDto>>("Topic not found.");

        var all = await _questionRepository.GetByTopicIdAsync(topicId);

        var filtered = all.AsEnumerable();

        if (!includeInactive || !isAdmin)
            filtered = filtered.Where(q => q.IsActive);

        if (difficulty.HasValue)
            filtered = filtered.Where(q => q.DifficultyLevel == difficulty.Value);

        var list = filtered.OrderByDescending(q => q.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var questionIds = items.Select(q => q.Id).ToList();
        var allOptions = (await _optionRepository.GetByQuestionIdsAsync(questionIds)).ToList();

        return Result.Success(new PagedResult<QuestionDto>
        {
            Items = items.Select(q => new QuestionDto
            {
                Id = q.Id,
                TopicId = q.TopicId,
                TopicName = topic.Name,
                Body = q.Body,
                DifficultyLevel = q.DifficultyLevel,
                IsActive = q.IsActive,
                CorrectAnswer = q.CorrectAnswer,
                Explanation = q.Explanation,
                Options = allOptions.Where(o => o.QuestionId == q.Id).Select(MapOption).ToList()
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<QuestionDto>> CreateAsync(CreateQuestionDto dto, Guid expertId)
    {
        var question = new Question
        {
            Id = Guid.NewGuid(),
            TopicId = dto.TopicId,
            ExpertId = expertId,
            Body = Sanitize(dto.Body),
            DifficultyLevel = dto.DifficultyLevel,
            IsActive = true,
            CorrectAnswer = dto.CorrectAnswer,
            Explanation = dto.Explanation,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _questionRepository.AddAsync(question);
        await _questionRepository.SaveChangesAsync();

        if (dto.Options?.Count > 0)
        {
            foreach (var optDto in dto.Options)
            {
                var option = new QuestionOption
                {
                    Id = Guid.NewGuid(),
                    QuestionId = question.Id,
                    OptionLetter = optDto.OptionLetter,
                    OptionText = optDto.OptionText,
                    IsCorrect = optDto.IsCorrect,
                    DisplayOrder = optDto.DisplayOrder
                };
                await _optionRepository.AddAsync(option);
            }
            await _optionRepository.SaveChangesAsync();
        }

        if (dto.Attachments?.Count > 0)
        {
            foreach (var attDto in dto.Attachments)
            {
                var attachment = new QuestionAttachment
                {
                    Id = Guid.NewGuid(),
                    QuestionId = question.Id,
                    FilePathUrl = attDto.FilePathUrl,
                    FileType = attDto.FileType,
                    DisplayOrder = attDto.DisplayOrder,
                    AltText = attDto.AltText,
                    LanguageCode = attDto.LanguageCode
                };
                await _attachmentRepository.AddAsync(attachment);
            }
            await _attachmentRepository.SaveChangesAsync();
        }

        var topic = await _topicRepository.GetByIdAsync(question.TopicId);
        var savedOptions = await _optionRepository.GetByQuestionIdAsync(question.Id);

        return Result.Success(new QuestionDto
        {
            Id = question.Id,
            TopicId = question.TopicId,
            TopicName = topic?.Name ?? string.Empty,
            Body = question.Body,
            DifficultyLevel = question.DifficultyLevel,
            IsActive = question.IsActive,
            CorrectAnswer = question.CorrectAnswer,
            Explanation = question.Explanation,
            Options = savedOptions.Select(MapOption).ToList(),
            Attachments = dto.Attachments?.Select(a => new QuestionAttachmentDto
            {
                Id = Guid.Empty,
                FilePathUrl = a.FilePathUrl,
                FileType = a.FileType,
                DisplayOrder = a.DisplayOrder,
                AltText = a.AltText,
                LanguageCode = a.LanguageCode
            }).ToList() ?? new()
        });
    }

    public async Task<Result<QuestionDto>> UpdateAsync(Guid questionId, CreateQuestionDto dto)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            return Result.Failure<QuestionDto>("Question not found.");

        question.TopicId = dto.TopicId;
        question.Body = Sanitize(dto.Body);
        question.DifficultyLevel = dto.DifficultyLevel;
        question.CorrectAnswer = dto.CorrectAnswer;
        question.Explanation = dto.Explanation;

        _questionRepository.Update(question);
        await _questionRepository.SaveChangesAsync();

        var existingOptions = (await _optionRepository.GetByQuestionIdAsync(questionId)).ToList();
        foreach (var opt in existingOptions)
            _optionRepository.Delete(opt);
        await _optionRepository.SaveChangesAsync();

        if (dto.Options?.Count > 0)
        {
            foreach (var optDto in dto.Options)
            {
                var option = new QuestionOption
                {
                    Id = Guid.NewGuid(),
                    QuestionId = questionId,
                    OptionLetter = optDto.OptionLetter,
                    OptionText = optDto.OptionText,
                    IsCorrect = optDto.IsCorrect,
                    DisplayOrder = optDto.DisplayOrder
                };
                await _optionRepository.AddAsync(option);
            }
            await _optionRepository.SaveChangesAsync();
        }

        var existingAttachments = (await _attachmentRepository.GetByQuestionIdAsync(questionId)).ToList();
        foreach (var att in existingAttachments)
            _attachmentRepository.Delete(att);
        await _attachmentRepository.SaveChangesAsync();

        if (dto.Attachments?.Count > 0)
        {
            foreach (var attDto in dto.Attachments)
            {
                var attachment = new QuestionAttachment
                {
                    Id = Guid.NewGuid(),
                    QuestionId = questionId,
                    FilePathUrl = attDto.FilePathUrl,
                    FileType = attDto.FileType,
                    DisplayOrder = attDto.DisplayOrder,
                    AltText = attDto.AltText,
                    LanguageCode = attDto.LanguageCode
                };
                await _attachmentRepository.AddAsync(attachment);
            }
            await _attachmentRepository.SaveChangesAsync();
        }

        var topic = await _topicRepository.GetByIdAsync(question.TopicId);
        var savedOptions = await _optionRepository.GetByQuestionIdAsync(questionId);

        return Result.Success(new QuestionDto
        {
            Id = question.Id,
            TopicId = question.TopicId,
            TopicName = topic?.Name ?? string.Empty,
            Body = question.Body,
            DifficultyLevel = question.DifficultyLevel,
            IsActive = question.IsActive,
            CorrectAnswer = question.CorrectAnswer,
            Explanation = question.Explanation,
            Options = savedOptions.Select(MapOption).ToList(),
            Attachments = dto.Attachments?.Select(a => new QuestionAttachmentDto
            {
                Id = Guid.Empty,
                FilePathUrl = a.FilePathUrl,
                FileType = a.FileType,
                DisplayOrder = a.DisplayOrder,
                AltText = a.AltText,
                LanguageCode = a.LanguageCode
            }).ToList() ?? new()
        });
    }

    public async Task<Result> SoftDeleteAsync(Guid questionId)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            return Result.Failure("Question not found.");

        question.IsActive = false;
        _questionRepository.Update(question);
        await _questionRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<QuestionAttachmentDto>> AddAttachmentAsync(Guid questionId, CreateAttachmentDto dto)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            return Result.Failure<QuestionAttachmentDto>("Question not found.");

        var attachment = new QuestionAttachment
        {
            Id = Guid.NewGuid(),
            QuestionId = questionId,
            FilePathUrl = dto.FilePathUrl,
            FileType = dto.FileType,
            DisplayOrder = dto.DisplayOrder,
            AltText = dto.AltText,
            LanguageCode = dto.LanguageCode
        };

        await _attachmentRepository.AddAsync(attachment);
        await _attachmentRepository.SaveChangesAsync();

        return Result.Success(new QuestionAttachmentDto
        {
            Id = attachment.Id,
            FilePathUrl = attachment.FilePathUrl,
            FileType = attachment.FileType,
            DisplayOrder = attachment.DisplayOrder,
            AltText = attachment.AltText,
            LanguageCode = attachment.LanguageCode
        });
    }

    public async Task<Result> RemoveAttachmentAsync(Guid questionId, Guid attachmentId)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            return Result.Failure("Question not found.");

        var attachment = await _attachmentRepository.GetByIdAsync(attachmentId);
        if (attachment is null || attachment.QuestionId != questionId)
            return Result.Failure("Attachment not found.");

        _attachmentRepository.Delete(attachment);
        await _attachmentRepository.SaveChangesAsync();

        return Result.Success();
    }
}
