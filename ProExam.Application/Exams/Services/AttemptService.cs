using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Exams.Interfaces;
using ProExam.Application.Reports.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Enums;
using ProExam.Domain.Interfaces.Repositories;
using Hangfire;
using System.Text.Json;

namespace ProExam.Application.Exams.Services;

public class AttemptService : IAttemptService
{
    private readonly IExamRepository _examRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;
    private readonly IAttemptQuestionRepository _attemptQuestionRepository;
    private readonly IExamCompositionRepository _examCompositionRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IQuestionAttachmentRepository _questionAttachmentRepository;
    private readonly IQuestionOptionRepository _questionOptionRepository;
    private readonly ICandidateAnswerRepository _candidateAnswerRepository;
    private readonly IRedisSessionService _redis;
    private readonly IDateTimeService _dateTimeService;
    private readonly IBackgroundJobClient _backgroundJobClient;

    public AttemptService(
        IExamRepository examRepository,
        IExamAttemptRepository examAttemptRepository,
        IAttemptQuestionRepository attemptQuestionRepository,
        IExamCompositionRepository examCompositionRepository,
        IQuestionRepository questionRepository,
        IPaymentRepository paymentRepository,
        ICandidateRepository candidateRepository,
        IQuestionOptionRepository questionOptionRepository,
        IQuestionAttachmentRepository questionAttachmentRepository,
        ICandidateAnswerRepository candidateAnswerRepository,
        IRedisSessionService redis,
        IDateTimeService dateTimeService,
        IBackgroundJobClient backgroundJobClient)
    {
        _examRepository = examRepository;
        _examAttemptRepository = examAttemptRepository;
        _attemptQuestionRepository = attemptQuestionRepository;
        _examCompositionRepository = examCompositionRepository;
        _questionRepository = questionRepository;
        _paymentRepository = paymentRepository;
        _candidateRepository = candidateRepository;
        _questionAttachmentRepository = questionAttachmentRepository;
        _questionOptionRepository = questionOptionRepository;
        _candidateAnswerRepository = candidateAnswerRepository;
        _redis = redis;
        _dateTimeService = dateTimeService;
        _backgroundJobClient = backgroundJobClient;
    }

    public async Task<Result<AttemptStartDto>> StartExamAsync(Guid examId, Guid candidateId)
    {
        var exam = await _examRepository.GetByIdAsync(examId);
        if (exam is null || exam.Status != ExamStatus.Published)
            return Result.Failure<AttemptStartDto>("Exam not found or is not available.");

        var payments = await _paymentRepository.GetByCandidateIdAsync(candidateId);
        if (!payments.Any(p => p.ExamId == examId && p.Status == PaymentStatus.Completed))
            return Result.Failure<AttemptStartDto>("You have not purchased this exam.");

        var existingAttempts = await _examAttemptRepository.GetByCandidateIdAsync(candidateId);
        if (existingAttempts.Any(a => a.ExamId == examId && a.Status == AttemptStatus.InProgress))
            return Result.Failure<AttemptStartDto>("You already have an active attempt for this exam. Resume your existing attempt instead.");

        var attempt = new ExamAttempt
        {
            Id = Guid.NewGuid(),
            CandidateId = candidateId,
            ExamId = examId,
            Status = AttemptStatus.InProgress,
            StartedAt = _dateTimeService.UtcNow
        };

        await _examAttemptRepository.AddAsync(attempt);
        await _examAttemptRepository.SaveChangesAsync();

        var compositions = await _examCompositionRepository.GetByExamIdAsync(examId);
        var orderIndex = 1;
        var questionList = new List<AttemptQuestion>();

        foreach (var comp in compositions)
        {
            var questions = (await _questionRepository.GetActiveByTopicIdAsync(comp.TopicId)).ToList();
            var selected = questions.OrderBy(_ => Random.Shared.Next()).Take(comp.QuestionCount);

            foreach (var question in selected)
            {
                var aq = new AttemptQuestion
                {
                    Id = Guid.NewGuid(),
                    ExamAttemptId = attempt.Id,
                    QuestionId = question.Id,
                    OrderIndex = orderIndex++,
                    TimeSpentSeconds = 0,
                    IsFlagged = false
                };
                questionList.Add(aq);
                await _attemptQuestionRepository.AddAsync(aq);
            }
        }
        await _attemptQuestionRepository.SaveChangesAsync();

        var durationSeconds = exam.DurationMinutes * 60;
        var sessionData = new
        {
            attemptId = attempt.Id,
            examId = exam.Id,
            startedAt = attempt.StartedAt,
            durationSeconds
        };

        await _redis.SetAsync($"exam_session:{attempt.Id}", sessionData, TimeSpan.FromMinutes(exam.DurationMinutes + 30));

        var questionIds = questionList.Select(q => q.QuestionId).Distinct().ToList();
        var optionsByQuestion = (await _questionOptionRepository.GetByQuestionIdsAsync(questionIds))
            .GroupBy(o => o.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var questionsDto = new List<AttemptQuestionDto>();
        foreach (var aq in questionList.OrderBy(q => q.OrderIndex))
        {
            var question = await _questionRepository.GetByIdAsync(aq.QuestionId);
            if (question is null) continue;

            var attachments = (await _questionAttachmentRepository.GetByQuestionIdAsync(aq.QuestionId))
                .Select(a => new AttemptAttachmentDto
                {
                    FilePathUrl = a.FilePathUrl,
                    FileType = a.FileType.ToString(),
                    DisplayOrder = a.DisplayOrder,
                    AltText = a.AltText,
                    LanguageCode = a.LanguageCode
                }).ToList();

            var options = optionsByQuestion.GetValueOrDefault(question.Id, new List<QuestionOption>())
                .Select(o => new QuestionOptionDto
                {
                    OptionLetter = o.OptionLetter,
                    OptionText = o.OptionText,
                    DisplayOrder = o.DisplayOrder
                }).ToList();

            questionsDto.Add(new AttemptQuestionDto
            {
                AttemptQuestionId = aq.Id,
                OrderIndex = aq.OrderIndex,
                QuestionBody = question.Body,
                QuestionType = question.QuestionType.ToString(),
                Options = options,
                Attachments = attachments
            });
        }

        return Result.Success(new AttemptStartDto
        {
            AttemptId = attempt.Id,
            ExamId = exam.Id,
            ExamTitle = exam.Title,
            NavigationType = exam.NavigationType.ToString(),
            DurationMinutes = exam.DurationMinutes,
            DurationSeconds = durationSeconds,
            StartedAt = attempt.StartedAt,
            Questions = questionsDto
        });
    }

    public async Task<Result<AttemptResumeDto>> ResumeAttemptAsync(Guid attemptId, Guid candidateId)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure<AttemptResumeDto>("Attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure<AttemptResumeDto>("You do not have permission to access this attempt.");

        if (attempt.Status == AttemptStatus.Completed)
            return Result.Failure<AttemptResumeDto>("This exam attempt has already been completed.");

        if (attempt.Status == AttemptStatus.Abandoned)
            return Result.Failure<AttemptResumeDto>("This exam attempt was abandoned due to timer expiry.");

        var exam = await _examRepository.GetByIdAsync(attempt.ExamId);
        if (exam is null)
            return Result.Failure<AttemptResumeDto>("Exam not found.");

        var elapsed = (int)(_dateTimeService.UtcNow - attempt.StartedAt).TotalSeconds;
        var remainingSeconds = Math.Max(0, (exam.DurationMinutes * 60) - elapsed);

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId))
            .OrderBy(aq => aq.OrderIndex)
            .ToList();

        var savedAnswers = await _redis.GetAsync<Dictionary<string, string?>>($"exam_autosave:{attemptId}");
        var flaggedStates = await _redis.GetAsync<Dictionary<string, bool>>($"exam_flags:{attemptId}");

        var questionIds = attemptQuestions.Select(q => q.QuestionId).Distinct().ToList();
        var optionsByQuestion = (await _questionOptionRepository.GetByQuestionIdsAsync(questionIds))
            .GroupBy(o => o.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var questionsDto = new List<ResumeQuestionDto>();
        foreach (var aq in attemptQuestions)
        {
            var question = await _questionRepository.GetByIdAsync(aq.QuestionId);
            if (question is null) continue;

            var attachments = (await _questionAttachmentRepository.GetByQuestionIdAsync(aq.QuestionId))
                .Select(a => new AttemptAttachmentDto
                {
                    FilePathUrl = a.FilePathUrl,
                    FileType = a.FileType.ToString(),
                    DisplayOrder = a.DisplayOrder,
                    AltText = a.AltText,
                    LanguageCode = a.LanguageCode
                }).ToList();

            var options = optionsByQuestion.GetValueOrDefault(question.Id, new List<QuestionOption>())
                .Select(o => new QuestionOptionDto
                {
                    OptionLetter = o.OptionLetter,
                    OptionText = o.OptionText,
                    DisplayOrder = o.DisplayOrder
                }).ToList();

            var aqIdStr = aq.Id.ToString();
            var saved = savedAnswers?.GetValueOrDefault(aqIdStr);
            var flagged = flaggedStates?.GetValueOrDefault(aqIdStr) ?? aq.IsFlagged;

            questionsDto.Add(new ResumeQuestionDto
            {
                AttemptQuestionId = aq.Id,
                OrderIndex = aq.OrderIndex,
                QuestionBody = question.Body,
                QuestionType = question.QuestionType.ToString(),
                Options = options,
                Attachments = attachments,
                SavedAnswer = saved,
                IsFlagged = flagged
            });
        }

        return Result.Success(new AttemptResumeDto
        {
            AttemptId = attempt.Id,
            ExamId = exam.Id,
            NavigationType = exam.NavigationType.ToString(),
            RemainingSeconds = remainingSeconds,
            Status = attempt.Status.ToString(),
            Questions = questionsDto
        });
    }

    public async Task<Result> AutosaveAnswerAsync(Guid attemptId, Guid attemptQuestionId, Guid candidateId, string? answerText)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure("Exam attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure("You do not have permission to modify this attempt.");

        if (attempt.Status != AttemptStatus.InProgress)
            return Result.Failure("This exam attempt is no longer active.");

        var attemptQuestions = await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId);
        var aq = attemptQuestions.FirstOrDefault(q => q.Id == attemptQuestionId);
        if (aq is null)
            return Result.Failure("Attempt question not found.");

        var exam = await _examRepository.GetByIdAsync(attempt.ExamId);
        if (exam is null)
            return Result.Failure("Exam not found.");

        if (exam.NavigationType == NavigationType.Linear)
        {
            var currentIndex = aq.OrderIndex;
            var maxAnswerable = attemptQuestions
                .Where(q => q.IsFlagged || !string.IsNullOrEmpty(
                    _redis.GetAsync<Dictionary<string, string?>>($"exam_autosave:{attemptId}")
                        .GetAwaiter().GetResult()?.GetValueOrDefault(q.Id.ToString())))
                .Select(q => q.OrderIndex)
                .DefaultIfEmpty(0)
                .Max();

            if (currentIndex > maxAnswerable + 1)
                return Result.Failure("Linear navigation does not allow answering this question yet.");
        }

        var key = $"exam_autosave:{attemptId}";
        var existing = await _redis.GetAsync<Dictionary<string, string?>>(key) ?? new Dictionary<string, string?>();
        existing[attemptQuestionId.ToString()] = answerText;
        await _redis.SetAsync(key, existing, TimeSpan.FromHours(4));

        return Result.Success();
    }

    public async Task<Result> BulkAutosaveAnswersAsync(Guid attemptId, Guid candidateId, BulkAutosaveRequestDto dto)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure("Exam attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure("You do not have permission to modify this attempt.");

        if (attempt.Status != AttemptStatus.InProgress)
            return Result.Failure("This exam attempt is no longer active.");

        var key = $"exam_autosave:{attemptId}";
        var existing = await _redis.GetAsync<Dictionary<string, string?>>(key) ?? new Dictionary<string, string?>();

        foreach (var item in dto.Answers)
            existing[item.AttemptQuestionId.ToString()] = item.AnswerText;

        await _redis.SetAsync(key, existing, TimeSpan.FromHours(4));

        return Result.Success();
    }

    public async Task<Result> FlagQuestionAsync(Guid attemptId, Guid attemptQuestionId, Guid candidateId, bool isFlagged)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure("Exam attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure("You do not have permission to modify this attempt.");

        if (attempt.Status != AttemptStatus.InProgress)
            return Result.Failure("This exam attempt is no longer active.");

        var attemptQuestions = await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId);
        var aq = attemptQuestions.FirstOrDefault(q => q.Id == attemptQuestionId);
        if (aq is null)
            return Result.Failure("Attempt question not found.");

        var key = $"exam_flags:{attemptId}";
        var existing = await _redis.GetAsync<Dictionary<string, bool>>(key) ?? new Dictionary<string, bool>();
        existing[attemptQuestionId.ToString()] = isFlagged;
        await _redis.SetAsync(key, existing, TimeSpan.FromHours(4));

        aq.IsFlagged = isFlagged;
        _attemptQuestionRepository.Update(aq);
        await _attemptQuestionRepository.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<AttemptSubmitResultDto>> SubmitAttemptAsync(Guid attemptId, Guid candidateId, SubmitFinalDto dto)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure<AttemptSubmitResultDto>("Attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure<AttemptSubmitResultDto>("You do not have permission to submit this attempt.");

        if (attempt.Status == AttemptStatus.Completed)
            return Result.Failure<AttemptSubmitResultDto>("This exam attempt has already been submitted.");

        if (attempt.Status == AttemptStatus.Abandoned)
            return Result.Failure<AttemptSubmitResultDto>("This exam attempt was abandoned. It cannot be submitted.");

        var exam = await _examRepository.GetByIdAsync(attempt.ExamId);
        if (exam is null)
            return Result.Failure<AttemptSubmitResultDto>("Exam not found.");

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId)).ToList();

        var autosaveKey = $"exam_autosave:{attemptId}";
        var autosavedAnswers = await _redis.GetAsync<Dictionary<string, string?>>(autosaveKey) ?? new Dictionary<string, string?>();

        var finalAnswerMap = dto.FinalAnswers
            .GroupBy(fa => fa.AttemptQuestionId)
            .ToDictionary(g => g.Key.ToString(), g => g.Last().AnswerText);

        var finalTimeMap = dto.FinalAnswers
            .GroupBy(fa => fa.AttemptQuestionId)
            .ToDictionary(g => g.Key, g => g.Last().TimeSpentSeconds);

        foreach (var kvp in finalAnswerMap)
            autosavedAnswers[kvp.Key] = kvp.Value;

        var correctCount = 0;
        var now = _dateTimeService.UtcNow;

        foreach (var aq in attemptQuestions)
        {
            var question = await _questionRepository.GetByIdAsync(aq.QuestionId);
            if (question is null) continue;

            var aqIdStr = aq.Id.ToString();
            var answerText = autosavedAnswers.GetValueOrDefault(aqIdStr);

            var isCorrect = !string.IsNullOrEmpty(answerText) &&
                string.Equals(answerText.Trim(), question.CorrectAnswer?.Trim(), StringComparison.OrdinalIgnoreCase);

            if (isCorrect)
                correctCount++;

            aq.TimeSpentSeconds = finalTimeMap.GetValueOrDefault(aq.Id);
            aq.IsCorrect = isCorrect;
            _attemptQuestionRepository.Update(aq);

            var candidateAnswer = new CandidateAnswer
            {
                Id = Guid.NewGuid(),
                AttemptQuestionId = aq.Id,
                AnswerText = answerText,
                IsCorrect = isCorrect,
                TimeSpentSeconds = aq.TimeSpentSeconds,
                SubmittedAt = now
            };
            await _candidateAnswerRepository.AddAsync(candidateAnswer);
            aq.CandidateAnswerId = candidateAnswer.Id;
            _attemptQuestionRepository.Update(aq);
        }

        await _attemptQuestionRepository.SaveChangesAsync();
        await _candidateAnswerRepository.SaveChangesAsync();

        var score = attemptQuestions.Count > 0
            ? (int)Math.Round((double)correctCount / attemptQuestions.Count * 100)
            : 0;
        var passed = score >= exam.PassScore;

        attempt.Score = score;
        attempt.Passed = passed;
        attempt.TotalTimeSeconds = (int)(_dateTimeService.UtcNow - attempt.StartedAt).TotalSeconds;
        attempt.Status = AttemptStatus.Completed;
        attempt.CompletedAt = _dateTimeService.UtcNow;

        _examAttemptRepository.Update(attempt);

        try
        {
            await _examAttemptRepository.SaveChangesAsync();
        }
        catch
        {
            return Result.Failure<AttemptSubmitResultDto>("Failed to save attempt. Please try again.");
        }

        _backgroundJobClient.Enqueue<IReportService>(rs => rs.GenerateReportAsync(attemptId));

        await _redis.RemoveAsync(autosaveKey);
        await _redis.RemoveAsync($"exam_flags:{attemptId}");
        await _redis.RemoveAsync($"exam_session:{attemptId}");

        return Result.Success(new AttemptSubmitResultDto
        {
            AttemptId = attempt.Id,
            Status = "Completed",
            Score = score,
            Passed = passed,
            TotalTimeSeconds = attempt.TotalTimeSeconds,
            ReportStatus = "generating",
            ReportUrl = $"/api/v1/reports/{attemptId}",
            Message = "Your exam has been submitted. Your detailed report will be ready shortly."
        });
    }

    public async Task<Result<List<QuestionProgressDto>>> GetQuestionProgressAsync(Guid attemptId, Guid candidateId)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure<List<QuestionProgressDto>>("Attempt not found.");

        if (attempt.CandidateId != candidateId)
            return Result.Failure<List<QuestionProgressDto>>("You do not have permission to access this attempt.");

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId))
            .OrderBy(aq => aq.OrderIndex)
            .ToList();

        if (attempt.Status == AttemptStatus.Completed || attempt.Status == AttemptStatus.Abandoned)
        {
            var progress = attemptQuestions.Select(aq =>
            {
                var status = aq.IsCorrect.HasValue
                    ? (aq.IsCorrect.Value ? "Correct" : "Incorrect")
                    : "Unanswered";
                return new QuestionProgressDto
                {
                    AttemptQuestionId = aq.Id,
                    OrderIndex = aq.OrderIndex,
                    Status = status,
                    IsFlagged = aq.IsFlagged
                };
            }).ToList();

            return Result.Success(progress);
        }

        var autosaved = await _redis.GetAsync<Dictionary<string, string?>>($"exam_autosave:{attemptId}")
                        ?? new Dictionary<string, string?>();
        var flagged = await _redis.GetAsync<Dictionary<string, bool>>($"exam_flags:{attemptId}")
                       ?? new Dictionary<string, bool>();

        var inProgress = attemptQuestions.Select(aq =>
        {
            var aqIdStr = aq.Id.ToString();
            var hasAnswer = autosaved.TryGetValue(aqIdStr, out var answer) && !string.IsNullOrEmpty(answer);
            return new QuestionProgressDto
            {
                AttemptQuestionId = aq.Id,
                OrderIndex = aq.OrderIndex,
                Status = hasAnswer ? "Answered" : "Unanswered",
                IsFlagged = flagged.TryGetValue(aqIdStr, out var f) ? f : aq.IsFlagged
            };
        }).ToList();

        return Result.Success(inProgress);
    }

    public async Task<Result> AbandonAttemptAsync(Guid attemptId)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure("Attempt not found.");

        if (attempt.Status != AttemptStatus.InProgress)
            return Result.Failure("Only InProgress attempts can be abandoned.");

        attempt.Status = AttemptStatus.Abandoned;
        attempt.CompletedAt = _dateTimeService.UtcNow;

        _examAttemptRepository.Update(attempt);
        await _examAttemptRepository.SaveChangesAsync();

        await _redis.RemoveAsync($"exam_autosave:{attemptId}");
        await _redis.RemoveAsync($"exam_flags:{attemptId}");
        await _redis.RemoveAsync($"exam_session:{attemptId}");

        return Result.Success();
    }
}
