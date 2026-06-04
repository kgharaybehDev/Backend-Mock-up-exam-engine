using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Exams.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Exams.Services;

public class ExamService : IExamService
{
    private readonly IExamRepository _examRepository;
    private readonly ITestBankRepository _testBankRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;
    private readonly IExamCompositionRepository _examCompositionRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeService _dateTimeService;

    public ExamService(IExamRepository examRepository, ITestBankRepository testBankRepository, ITopicRepository topicRepository, IQuestionRepository questionRepository, IExamAttemptRepository examAttemptRepository, IExamCompositionRepository examCompositionRepository, IPaymentRepository paymentRepository, ICandidateRepository candidateRepository, IUserRepository userRepository, IDateTimeService dateTimeService)
    {
        _examRepository = examRepository;
        _testBankRepository = testBankRepository;
        _topicRepository = topicRepository;
        _questionRepository = questionRepository;
        _examAttemptRepository = examAttemptRepository;
        _examCompositionRepository = examCompositionRepository;
        _paymentRepository = paymentRepository;
        _candidateRepository = candidateRepository;
        _userRepository = userRepository;
        _dateTimeService = dateTimeService;
    }

    public async Task<Result<PagedResult<ExamListItemDto>>> GetPublishedExamsAsync(string? country, string? certificationType, int page, int pageSize, Guid? currentUserId = null)
    {
        var exams = await _examRepository.GetPublishedExamsAsync();
        var result = new List<ExamListItemDto>();

        foreach (var exam in exams)
        {
            var testBank = await _testBankRepository.GetByIdAsync(exam.TestBankId);

            if (country is not null && testBank?.Country != country)
                continue;
            if (certificationType is not null && testBank?.CertificationType != certificationType)
                continue;

            var compositions = await _examCompositionRepository.GetByExamIdAsync(exam.Id);
            var totalQuestions = compositions.Sum(c => c.QuestionCount);

            var isPurchased = false;
            if (currentUserId.HasValue)
            {
                var candidate = await GetCandidateIdAsync(currentUserId.Value);
                if (candidate.HasValue)
                {
                    var payments = await _paymentRepository.GetByCandidateIdAsync(candidate.Value);
                    isPurchased = payments.Any(p => p.ExamId == exam.Id && p.Status == PaymentStatus.Completed);
                }
            }

            result.Add(new ExamListItemDto
            {
                ExamId = exam.Id,
                Title = exam.Title,
                Description = exam.Description,
                Country = testBank?.Country ?? string.Empty,
                CertificationType = testBank?.CertificationType ?? string.Empty,
                DurationMinutes = exam.DurationMinutes,
                PassScore = exam.PassScore,
                NavigationType = exam.NavigationType.ToString(),
                Price = exam.Price,
                Currency = "QAR",
                TotalQuestions = totalQuestions,
                IsPurchased = isPurchased
            });
        }

        var totalCount = result.Count;
        var paged = result.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Result.Success(new PagedResult<ExamListItemDto>
        {
            Items = paged,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<Result<ExamDetailDto>> GetExamByIdAsync(Guid examId, Guid? currentUserId = null)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure<ExamDetailDto>("Exam not found.");

        var testBank = await _testBankRepository.GetByIdAsync(exam.TestBankId);
        var compositions = await _examCompositionRepository.GetByExamIdAsync(exam.Id);
        var compositionInfo = new List<ExamCompositionInfo>();

        foreach (var comp in compositions)
        {
            var topic = await _topicRepository.GetByIdAsync(comp.TopicId);
            compositionInfo.Add(new ExamCompositionInfo
            {
                TopicName = topic?.Name ?? string.Empty,
                QuestionCount = comp.QuestionCount
            });
        }

        var isPurchased = false;
        var candidateAttempts = 0;

        if (currentUserId.HasValue)
        {
            var candidate = await GetCandidateIdAsync(currentUserId.Value);
            if (candidate.HasValue)
            {
                var payments = await _paymentRepository.GetByCandidateIdAsync(candidate.Value);
                isPurchased = payments.Any(p => p.ExamId == exam.Id && p.Status == PaymentStatus.Completed);

                var attempts = await _examAttemptRepository.GetByCandidateIdAsync(candidate.Value);
                candidateAttempts = attempts.Count(a => a.ExamId == examId);
            }
        }

        return Result.Success(new ExamDetailDto
        {
            ExamId = exam.Id,
            Title = exam.Title,
            Description = exam.Description,
            Notes = exam.Notes,
            DurationMinutes = exam.DurationMinutes,
            PassScore = exam.PassScore,
            NavigationType = exam.NavigationType.ToString(),
            Price = exam.Price,
            Currency = "QAR",
            Composition = compositionInfo,
            IsPurchased = isPurchased,
            CandidateAttempts = candidateAttempts
        });
    }

    public async Task<Result<ExamDto>> CreateExamAsync(CreateExamDto dto, Guid expertId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(dto.TestBankId);
        if (testBank is null)
            return Result.Failure<ExamDto>("Test bank not found.");

        foreach (var comp in dto.Compositions)
        {
            var topic = await _topicRepository.GetByIdAsync(comp.TopicId);
            if (topic is null || topic.TestBankId != dto.TestBankId)
                return Result.Failure<ExamDto>($"Topic {comp.TopicId} not found in this test bank.");

            var activeCount = (await _questionRepository.GetActiveByTopicIdAsync(comp.TopicId)).Count();
            if (activeCount < comp.QuestionCount)
                return Result.Failure<ExamDto>($"Topic \"{topic.Name}\" has only {activeCount} active questions but {comp.QuestionCount} were requested.");
        }

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            TestBankId = dto.TestBankId,
            ExpertId = expertId,
            Title = dto.Title,
            Description = dto.Description,
            Notes = dto.Notes,
            DurationMinutes = dto.DurationMinutes,
            PassScore = dto.PassScore,
            NavigationType = dto.NavigationType,
            Price = dto.Price,
            Status = ExamStatus.Draft,
            CreatedAt = _dateTimeService.UtcNow
        };

        await _examRepository.AddAsync(exam);
        await _examRepository.SaveChangesAsync();

        foreach (var comp in dto.Compositions)
        {
            var composition = new ExamComposition
            {
                Id = Guid.NewGuid(),
                ExamId = exam.Id,
                TopicId = comp.TopicId,
                QuestionCount = comp.QuestionCount
            };
            await _examCompositionRepository.AddAsync(composition);
        }
        await _examCompositionRepository.SaveChangesAsync();

        var compositionDtos = dto.Compositions.Select(c => new ExamCompositionDto
        {
            TopicId = c.TopicId,
            TopicName = string.Empty,
            QuestionCount = c.QuestionCount
        }).ToList();

        return Result.Success(new ExamDto
        {
            Id = exam.Id,
            TestBankId = exam.TestBankId,
            TestBankName = testBank.Name,
            Title = exam.Title,
            Description = exam.Description,
            Notes = exam.Notes,
            DurationMinutes = exam.DurationMinutes,
            PassScore = exam.PassScore,
            NavigationType = exam.NavigationType,
            Status = exam.Status,
            Price = exam.Price,
            Compositions = compositionDtos
        });
    }

    public async Task<Result<ExamDto>> UpdateExamAsync(Guid examId, CreateExamDto dto)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure<ExamDto>("Exam not found.");

        if (exam.Status == ExamStatus.Archived)
            return Result.Failure<ExamDto>("Archived exams cannot be modified.");

        var inProgressAttempts = (await _examAttemptRepository.GetByExamIdAsync(examId))
            .Any(a => a.Status == AttemptStatus.InProgress);
        if (inProgressAttempts)
            return Result.Failure<ExamDto>("Cannot modify composition while candidates have active attempts on this exam.");

        var testBank = await _testBankRepository.GetByIdAsync(dto.TestBankId);
        if (testBank is null)
            return Result.Failure<ExamDto>("Test bank not found.");

        foreach (var comp in dto.Compositions)
        {
            var topic = await _topicRepository.GetByIdAsync(comp.TopicId);
            if (topic is null || topic.TestBankId != dto.TestBankId)
                return Result.Failure<ExamDto>($"Topic {comp.TopicId} not found in this test bank.");

            var activeCount = (await _questionRepository.GetActiveByTopicIdAsync(comp.TopicId)).Count();
            if (activeCount < comp.QuestionCount)
                return Result.Failure<ExamDto>($"Topic \"{topic.Name}\" has only {activeCount} active questions but {comp.QuestionCount} were requested.");
        }

        exam.TestBankId = dto.TestBankId;
        exam.Title = dto.Title;
        exam.Description = dto.Description;
        exam.Notes = dto.Notes;
        exam.DurationMinutes = dto.DurationMinutes;
        exam.PassScore = dto.PassScore;
        exam.NavigationType = dto.NavigationType;
        exam.Price = dto.Price;

        _examRepository.Update(exam);
        await _examRepository.SaveChangesAsync();

        var existingCompositions = (await _examCompositionRepository.GetByExamIdAsync(examId)).ToList();
        foreach (var comp in existingCompositions)
            _examCompositionRepository.Delete(comp);
        await _examCompositionRepository.SaveChangesAsync();

        foreach (var comp in dto.Compositions)
        {
            var composition = new ExamComposition
            {
                Id = Guid.NewGuid(),
                ExamId = exam.Id,
                TopicId = comp.TopicId,
                QuestionCount = comp.QuestionCount
            };
            await _examCompositionRepository.AddAsync(composition);
        }
        await _examCompositionRepository.SaveChangesAsync();

        var compositionDtos = dto.Compositions.Select(c => new ExamCompositionDto
        {
            TopicId = c.TopicId,
            TopicName = string.Empty,
            QuestionCount = c.QuestionCount
        }).ToList();

        return Result.Success(new ExamDto
        {
            Id = exam.Id,
            TestBankId = exam.TestBankId,
            TestBankName = testBank.Name,
            Title = exam.Title,
            Description = exam.Description,
            Notes = exam.Notes,
            DurationMinutes = exam.DurationMinutes,
            PassScore = exam.PassScore,
            NavigationType = exam.NavigationType,
            Status = exam.Status,
            Price = exam.Price,
            Compositions = compositionDtos
        });
    }

    public async Task<Result> PublishExamAsync(Guid examId)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure("Exam not found.");

        if (exam.Status == ExamStatus.Published)
            return Result.Failure("Exam is already published.");

        if (exam.Status == ExamStatus.Archived)
            return Result.Failure("Cannot publish an archived exam.");

        var compositions = await _examCompositionRepository.GetByExamIdAsync(examId);
        foreach (var comp in compositions)
        {
            var topic = await _topicRepository.GetByIdAsync(comp.TopicId);
            var activeCount = (await _questionRepository.GetActiveByTopicIdAsync(comp.TopicId)).Count();
            if (activeCount < comp.QuestionCount)
                return Result.Failure($"Cannot publish: topic \"{topic?.Name ?? "Unknown"}\" has only {activeCount} active questions but {comp.QuestionCount} are required by the composition.");
        }

        exam.Status = ExamStatus.Published;
        _examRepository.Update(exam);
        await _examRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> ArchiveExamAsync(Guid examId)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure("Exam not found.");

        if (exam.Status == ExamStatus.Archived)
            return Result.Failure("Exam is already archived.");

        exam.Status = ExamStatus.Archived;
        _examRepository.Update(exam);
        await _examRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> DeleteExamAsync(Guid examId)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure("Exam not found.");

        if (exam.Status != ExamStatus.Draft)
            return Result.Failure("Only Draft exams with no purchase history can be deleted.");

        var attempts = await _examAttemptRepository.GetByExamIdAsync(examId);
        var candidateIds = attempts.Select(a => a.CandidateId).Distinct().ToList();
        var hasCompletedPayment = false;

        foreach (var cid in candidateIds)
        {
            var payments = await _paymentRepository.GetByCandidateIdAsync(cid);
            if (payments.Any(p => p.ExamId == examId && p.Status == PaymentStatus.Completed))
            {
                hasCompletedPayment = true;
                break;
            }
        }

        if (hasCompletedPayment)
            return Result.Failure("Only Draft exams with no purchase history can be deleted.");

        var compositions = await _examCompositionRepository.GetByExamIdAsync(examId);
        foreach (var comp in compositions)
            _examCompositionRepository.Delete(comp);
        await _examCompositionRepository.SaveChangesAsync();

        _examRepository.Delete(exam);
        await _examRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<PagedResult<AttemptSummaryDto>>> GetExamAttemptsAsync(Guid examId, string? status, int page, int pageSize)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null)
            return Result.Failure<PagedResult<AttemptSummaryDto>>("Exam not found.");

        var allAttempts = await _examAttemptRepository.GetByExamIdAsync(examId);

        var filtered = allAttempts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AttemptStatus>(status, true, out var parsedStatus))
            filtered = filtered.Where(a => a.Status == parsedStatus);

        var list = filtered.OrderByDescending(a => a.StartedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var dtos = new List<AttemptSummaryDto>();
        foreach (var item in items)
        {
            var user = await _userRepository.GetByIdAsync(item.CandidateId);
            dtos.Add(new AttemptSummaryDto
            {
                AttemptId = item.Id,
                CandidateId = item.CandidateId,
                CandidateName = user is not null ? $"{user.FirstName} {user.LastName}" : null,
                Score = item.Score,
                Passed = item.Passed,
                Status = item.Status.ToString(),
                StartedAt = item.StartedAt,
                CompletedAt = item.CompletedAt
            });
        }

        return Result.Success(new PagedResult<AttemptSummaryDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        });
    }

    private async Task<Guid?> GetCandidateIdAsync(Guid userId)
    {
        var candidate = await _candidateRepository.GetByUserIdAsync(userId);
        return candidate?.Id;
    }
}
