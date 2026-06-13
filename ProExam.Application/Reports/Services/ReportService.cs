using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Reports.DTOs;
using ProExam.Application.Reports.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using System.Text.Json;

namespace ProExam.Application.Reports.Services;

public class ReportService : IReportService
{
    private readonly IExamReportRepository _examReportRepository;
    private readonly IReportTopicBreakdownRepository _reportTopicBreakdownRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;
    private readonly IAttemptQuestionRepository _attemptQuestionRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IQuestionOptionRepository _questionOptionRepository;
    private readonly ICandidateAnswerRepository _candidateAnswerRepository;
    private readonly IExamRepository _examRepository;
    private readonly IUserRepository _userRepository;
    private readonly IQuestionAttachmentRepository _questionAttachmentRepository;
    private readonly IDateTimeService _dateTimeService;

    public ReportService(
        IExamReportRepository examReportRepository,
        IReportTopicBreakdownRepository reportTopicBreakdownRepository,
        IExamAttemptRepository examAttemptRepository,
        IAttemptQuestionRepository attemptQuestionRepository,
        ITopicRepository topicRepository,
        IQuestionRepository questionRepository,
        IQuestionOptionRepository questionOptionRepository,
        ICandidateAnswerRepository candidateAnswerRepository,
        IExamRepository examRepository,
        IUserRepository userRepository,
        IQuestionAttachmentRepository questionAttachmentRepository,
        IDateTimeService dateTimeService)
    {
        _examReportRepository = examReportRepository;
        _reportTopicBreakdownRepository = reportTopicBreakdownRepository;
        _examAttemptRepository = examAttemptRepository;
        _attemptQuestionRepository = attemptQuestionRepository;
        _topicRepository = topicRepository;
        _questionRepository = questionRepository;
        _questionOptionRepository = questionOptionRepository;
        _candidateAnswerRepository = candidateAnswerRepository;
        _examRepository = examRepository;
        _userRepository = userRepository;
        _questionAttachmentRepository = questionAttachmentRepository;
        _dateTimeService = dateTimeService;
    }

    public async Task<Result<ReportQueryResult>> GetReportByAttemptIdAsync(Guid attemptId, Guid userId)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure<ReportQueryResult>("Attempt not found.");

        var isOwner = attempt.CandidateId == userId;
        if (!isOwner)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null || user.RoleId > 2)
                return Result.Failure<ReportQueryResult>("You do not have permission to view this report.");
        }

        var exam = await _examRepository.GetByIdAsync(attempt.ExamId);

        if (attempt.Status != Domain.Enums.AttemptStatus.Completed)
            return Result.Failure<ReportQueryResult>("Report not found. Ensure the attempt is completed.");

        var report = await _examReportRepository.GetByExamAttemptIdAsync(attemptId);
        if (report is null)
        {
            return Result.Success(new ReportQueryResult
            {
                Status = ReportStatus.Generating,
                EstimatedWaitSeconds = 30
            });
        }

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId))
            .OrderBy(aq => aq.OrderIndex)
            .ToList();

        var questionIds = attemptQuestions.Select(aq => aq.QuestionId).Distinct().ToList();
        var questions = (await _questionRepository.GetByIdsAsync(questionIds))
            .ToDictionary(q => q.Id);

        var topics = (await _topicRepository.GetAllAsync())
            .ToDictionary(t => t.Id);

        var optionsByQuestion = (await _questionOptionRepository.GetByQuestionIdsAsync(questionIds))
            .GroupBy(o => o.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var topicGroups = new List<TopicBreakdownDto>();
        var topicBreakdowns = await _reportTopicBreakdownRepository.GetByReportIdAsync(report.Id);
        if (topicBreakdowns.Count > 0)
        {
            foreach (var tb in topicBreakdowns)
            {
                var topic = topics.GetValueOrDefault(tb.TopicId);
                topicGroups.Add(new TopicBreakdownDto
                {
                    TopicName = topic?.Name ?? "Unknown",
                    CorrectCount = tb.CorrectCount,
                    IncorrectCount = tb.IncorrectCount,
                    ScorePercent = tb.ScorePercent,
                    TimeSpentSeconds = tb.TimeSpentSeconds,
                    TotalQuestions = tb.CorrectCount + tb.IncorrectCount
                });
            }
        }
        else
        {
            foreach (var group in attemptQuestions
                .GroupBy(aq =>
                {
                    var q = questions.GetValueOrDefault(aq.QuestionId);
                    return q?.TopicId ?? Guid.Empty;
                })
                .Where(g => g.Key != Guid.Empty))
            {
                var total = group.Count();
                var correct = group.Count(aq => aq.IsCorrect == true);
                var topic = topics.GetValueOrDefault(group.Key);

                topicGroups.Add(new TopicBreakdownDto
                {
                    TopicName = topic?.Name ?? "Unknown",
                    CorrectCount = correct,
                    IncorrectCount = total - correct,
                    ScorePercent = total > 0 ? Math.Round((decimal)correct / total * 100, 2) : 0,
                    TimeSpentSeconds = group.Sum(aq => aq.TimeSpentSeconds),
                    TotalQuestions = total
                });
            }
        }

        var attemptQuestionIds = attemptQuestions.Select(aq => aq.Id).ToList();
        var candidateAnswers = (await _candidateAnswerRepository.GetByAttemptQuestionIdsAsync(attemptQuestionIds))
            .ToDictionary(ca => ca.AttemptQuestionId);

        var flaggedQuestionDtos = new List<FlaggedQuestionDto>();
        foreach (var aq in attemptQuestions.Where(q => q.IsFlagged))
        {
            var question = questions.GetValueOrDefault(aq.QuestionId);
            if (question is null) continue;

            var ca = candidateAnswers.GetValueOrDefault(aq.Id);
            flaggedQuestionDtos.Add(new FlaggedQuestionDto
            {
                OrderIndex = aq.OrderIndex,
                QuestionBody = question.Body,
                YourAnswer = ca?.AnswerText,
                CorrectAnswer = question.CorrectAnswer,
                Explanation = question.Explanation
            });
        }

        var times = attemptQuestions.Where(aq => aq.TimeSpentSeconds > 0).Select(aq => aq.TimeSpentSeconds).ToList();
        var minTime = times.Count > 0 ? times.Min() : 0;
        var maxTime = times.Count > 0 ? times.Max() : 0;
        var avgTime = times.Count > 0 ? Math.Round(times.Average(), 1) : 0.0;

        var totalFlagged = attemptQuestions.Count(aq => aq.IsFlagged);

        var correctTimeList = attemptQuestions
            .Where(aq => aq.IsCorrect == true && aq.TimeSpentSeconds > 0)
            .Select(aq => aq.TimeSpentSeconds)
            .ToList();
        var incorrectTimeList = attemptQuestions
            .Where(aq => aq.IsCorrect == false && aq.TimeSpentSeconds > 0)
            .Select(aq => aq.TimeSpentSeconds)
            .ToList();

        var diffGroups = attemptQuestions
            .GroupBy(aq =>
            {
                var q = questions.GetValueOrDefault(aq.QuestionId);
                return q?.DifficultyLevel;
            })
            .Where(g => g.Key.HasValue)
            .ToList();
        var difficultyBreakdowns = diffGroups.Select(g =>
        {
            var level = g.Key!.Value;
            var total = g.Count();
            var correct = g.Count(aq => aq.IsCorrect == true);
            var levelName = level switch { 1 => "Easy", 2 => "Medium", 3 => "Hard", _ => "Unknown" };
            return new DifficultyBreakdownDto
            {
                Level = level,
                LevelName = levelName,
                CorrectCount = correct,
                TotalQuestions = total,
                ScorePercent = total > 0 ? Math.Round((decimal)correct / total * 100, 2) : 0
            };
        }).OrderBy(d => d.Level).ToList();

        return Result.Success(new ReportQueryResult
        {
            Status = ReportStatus.Ready,
            Report = new ExamReportDto
            {
                ReportId = report.Id,
                AttemptId = attempt.Id,
                ExamTitle = exam?.Title ?? string.Empty,
                Score = attempt.Score,
                Passed = attempt.Passed,
                PassScore = exam?.PassScore ?? 0,
                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt,
                TotalTimeSeconds = attempt.TotalTimeSeconds,
                MinTimeSeconds = minTime,
                MaxTimeSeconds = maxTime,
                AvgTimeSeconds = avgTime,
                TotalFlaggedCount = totalFlagged,
                AvgTimeCorrectAnswersSeconds = correctTimeList.Count > 0 ? (int)Math.Round(correctTimeList.Average()) : 0,
                AvgTimeIncorrectAnswersSeconds = incorrectTimeList.Count > 0 ? (int)Math.Round(incorrectTimeList.Average()) : 0,
                TopicBreakdowns = topicGroups,
                DifficultyBreakdowns = difficultyBreakdowns,
                FlaggedQuestions = flaggedQuestionDtos,
                Recommendations = report.Recommendations,
                GeneratedAt = report.GeneratedAt
            }
        });
    }

    public async Task<Result<PaginatedQuestionsResult>> GetQuestionsByAttemptIdAsync(Guid attemptId, Guid userId, int page, int pageSize, string? status)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null)
            return Result.Failure<PaginatedQuestionsResult>("Attempt not found.");

        var isOwner = attempt.CandidateId == userId;
        if (!isOwner)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null || user.RoleId > 2)
                return Result.Failure<PaginatedQuestionsResult>("You do not have permission to view this report.");
        }

        if (attempt.Status != Domain.Enums.AttemptStatus.Completed)
            return Result.Failure<PaginatedQuestionsResult>("Report not found. Ensure the attempt is completed.");

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId))
            .OrderBy(aq => aq.OrderIndex)
            .ToList();

        var filtered = attemptQuestions.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            filtered = status.ToLowerInvariant() switch
            {
                "correct" => filtered.Where(aq => aq.IsCorrect == true),
                "incorrect" => filtered.Where(aq => aq.IsCorrect == false),
                "flagged" => filtered.Where(aq => aq.IsFlagged),
                _ => filtered
            };
        }

        var pagedList = filtered.ToList();
        var totalCount = pagedList.Count;
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        var pagedItems = pagedList.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        if (pagedItems.Count == 0)
        {
            return Result.Success(new PaginatedQuestionsResult
            {
                Items = new List<PerQuestionDetailDto>(),
                TotalCount = totalCount,
                TotalPages = totalPages,
                CurrentPage = page,
                PageSize = pageSize
            });
        }

        var questionIds = pagedItems.Select(aq => aq.QuestionId).Distinct().ToList();
        var questions = (await _questionRepository.GetByIdsAsync(questionIds))
            .ToDictionary(q => q.Id);

        var topics = (await _topicRepository.GetAllAsync())
            .ToDictionary(t => t.Id);

        var optionsByQuestion = (await _questionOptionRepository.GetByQuestionIdsAsync(questionIds))
            .GroupBy(o => o.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var pagedAttemptQuestionIds = pagedItems.Select(aq => aq.Id).ToList();
        var candidateAnswers = (await _candidateAnswerRepository.GetByAttemptQuestionIdsAsync(pagedAttemptQuestionIds))
            .ToDictionary(ca => ca.AttemptQuestionId);

        var attachmentsByQuestion = (await _questionAttachmentRepository.GetByQuestionIdsAsync(questionIds))
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var details = new List<PerQuestionDetailDto>();
        foreach (var aq in pagedItems)
        {
            var question = questions.GetValueOrDefault(aq.QuestionId);
            if (question is null) continue;

            var topic = topics.GetValueOrDefault(question.TopicId);
            var options = optionsByQuestion.GetValueOrDefault(question.Id, new List<QuestionOption>())
                .Select(o => new QuestionOptionDto
                {
                    OptionLetter = o.OptionLetter,
                    OptionText = o.OptionText,
                    DisplayOrder = o.DisplayOrder
                }).ToList();

            var ca = candidateAnswers.GetValueOrDefault(aq.Id);

            var attachments = attachmentsByQuestion.GetValueOrDefault(question.Id, new List<QuestionAttachment>())
                .Select(a => new AttemptAttachmentDto
                {
                    FilePathUrl = a.FilePathUrl,
                    FileType = a.FileType.ToString(),
                    DisplayOrder = a.DisplayOrder,
                    AltText = a.AltText,
                    LanguageCode = a.LanguageCode
                }).ToList();

            details.Add(new PerQuestionDetailDto
            {
                OrderIndex = aq.OrderIndex,
                QuestionBody = question.Body,
                Options = options,
                YourAnswer = ca?.AnswerText,
                CorrectAnswer = question.CorrectAnswer,
                TimeSpentSeconds = aq.TimeSpentSeconds,
                IsFlagged = aq.IsFlagged,
                IsCorrect = aq.IsCorrect,
                TopicName = topic?.Name ?? "Unknown",
                Explanation = question.Explanation,
                DifficultyLevel = question.DifficultyLevel,
                Attachments = attachments
            });
        }

        return Result.Success(new PaginatedQuestionsResult
        {
            Items = details,
            TotalCount = totalCount,
            TotalPages = totalPages,
            CurrentPage = page,
            PageSize = pageSize
        });
    }

    public async Task GenerateReportAsync(Guid attemptId)
    {
        var attempt = await _examAttemptRepository.GetByIdAsync(attemptId);
        if (attempt is null || attempt.Status != Domain.Enums.AttemptStatus.Completed)
            return;

        var existingReport = await _examReportRepository.GetByExamAttemptIdAsync(attemptId);
        if (existingReport is not null)
            return;

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId)).ToList();

        var questionIds = attemptQuestions.Select(aq => aq.QuestionId).Distinct().ToList();
        var questions = (await _questionRepository.GetByIdsAsync(questionIds))
            .ToDictionary(q => q.Id);

        var topicIds = questions.Values.Select(q => q.TopicId).Distinct().ToList();
        var topics = (await _topicRepository.GetAllAsync())
            .Where(t => topicIds.Contains(t.Id))
            .ToDictionary(t => t.Id);

        var topicIncorrectCounts = new Dictionary<Guid, int>();
        var topicTotalCounts = new Dictionary<Guid, int>();
        var topicTimeSums = new Dictionary<Guid, int>();

        var timesByTopic = new Dictionary<Guid, List<int>>();
        var correctTimes = new List<int>();
        var incorrectTimes = new List<int>();

        foreach (var aq in attemptQuestions)
        {
            var question = questions.GetValueOrDefault(aq.QuestionId);
            if (question is null) continue;

            var tid = question.TopicId;

            topicTotalCounts[tid] = topicTotalCounts.GetValueOrDefault(tid) + 1;
            topicTimeSums[tid] = topicTimeSums.GetValueOrDefault(tid) + aq.TimeSpentSeconds;

            if (!topicIncorrectCounts.ContainsKey(tid))
                topicIncorrectCounts[tid] = 0;
            if (aq.IsCorrect == false)
                topicIncorrectCounts[tid]++;

            if (!timesByTopic.ContainsKey(tid))
                timesByTopic[tid] = new List<int>();
            timesByTopic[tid].Add(aq.TimeSpentSeconds);

            if (aq.IsCorrect == true)
                correctTimes.Add(aq.TimeSpentSeconds);
            else
                incorrectTimes.Add(aq.TimeSpentSeconds);
        }

        var totalFlagged = attemptQuestions.Count(aq => aq.IsFlagged);

        var flaggedQuestionIds = attemptQuestions
            .Where(aq => aq.IsFlagged)
            .Select(aq => aq.QuestionId)
            .ToList();

        var report = new ExamReport
        {
            Id = Guid.NewGuid(),
            ExamAttemptId = attemptId,
            CandidateId = attempt.CandidateId,
            FlaggedQuestions = JsonSerializer.Serialize(flaggedQuestionIds),
            Recommendations = GenerateRecommendations(
                attemptQuestions,
                topics,
                questions,
                timesByTopic,
                correctTimes,
                incorrectTimes),
            GeneratedAt = _dateTimeService.UtcNow
        };

        await _examReportRepository.AddAsync(report);
        await _examReportRepository.SaveChangesAsync();

        var topicBreakdowns = new List<ReportTopicBreakdown>();
        foreach (var kvp in topicTotalCounts)
        {
            var tid = kvp.Key;
            var total = kvp.Value;
            var incorrect = topicIncorrectCounts.GetValueOrDefault(tid);
            var correct = total - incorrect;
            var timeSpent = topicTimeSums.GetValueOrDefault(tid);

            topicBreakdowns.Add(new ReportTopicBreakdown
            {
                Id = Guid.NewGuid(),
                ReportId = report.Id,
                TopicId = tid,
                CorrectCount = correct,
                IncorrectCount = incorrect,
                ScorePercent = total > 0
                    ? Math.Round((decimal)correct / total * 100, 2)
                    : 0,
                TimeSpentSeconds = timeSpent
            });
        }

        foreach (var tb in topicBreakdowns)
            await _reportTopicBreakdownRepository.AddAsync(tb);

        await _reportTopicBreakdownRepository.SaveChangesAsync();
    }

    private static string? GenerateRecommendations(
        List<AttemptQuestion> attemptQuestions,
        Dictionary<Guid, Topic> topics,
        Dictionary<Guid, Question> questions,
        Dictionary<Guid, List<int>> timesByTopic,
        List<int> correctTimes,
        List<int> incorrectTimes)
    {
        var recommendations = new List<string>();

        var weakTopicGroups = attemptQuestions
            .Where(aq => aq.IsCorrect == false)
            .GroupBy(aq =>
            {
                var q = questions.GetValueOrDefault(aq.QuestionId);
                return q?.TopicId ?? Guid.Empty;
            })
            .Where(g => g.Key != Guid.Empty)
            .OrderByDescending(g => g.Count())
            .Take(3)
            .ToList();

        if (weakTopicGroups.Count > 0)
        {
            var weakTopicNames = weakTopicGroups
                .Select(g =>
                {
                    var topic = topics.GetValueOrDefault(g.Key);
                    return topic?.Name ?? "Unknown";
                })
                .ToList();

            recommendations.Add(
                $"Focus your study on: {string.Join(", ", weakTopicNames)}. " +
                $"These topics had the most incorrect answers.");

            var allTimes = attemptQuestions.Select(aq => aq.TimeSpentSeconds).Where(t => t > 0).ToList();
            var avgOverall = allTimes.Count > 0 ? allTimes.Average() : 0;

            foreach (var group in weakTopicGroups)
            {
                var topic = topics.GetValueOrDefault(group.Key);
                var tName = topic?.Name ?? "Unknown";
                var topicTimes = timesByTopic.GetValueOrDefault(group.Key, new List<int>())
                    .Where(t => t > 0).ToList();
                var avgTopicTime = topicTimes.Count > 0 ? topicTimes.Average() : 0;

                if (avgTopicTime > 0 && avgTopicTime < avgOverall * 0.7)
                {
                    recommendations.Add(
                        $"You spent only ~{avgTopicTime:F0}s on average per question in {tName}, " +
                        $"which is below your overall average of ~{avgOverall:F0}s. " +
                        $"Consider allocating more time to this topic.");
                }
            }
        }

        if (correctTimes.Count > 0 && incorrectTimes.Count > 0)
        {
            var avgCorrectTime = correctTimes.Average();
            var avgIncorrectTime = incorrectTimes.Average();

            if (avgIncorrectTime < avgCorrectTime * 0.6)
            {
                recommendations.Add(
                    "You answered incorrectly on questions where you spent significantly less time " +
                    $"({avgIncorrectTime:F0}s vs {avgCorrectTime:F0}s on correct ones). " +
                    "Try to slow down and read questions more carefully.");
            }
        }

        if (recommendations.Count == 0)
        {
            return JsonSerializer.Serialize(new
            {
                FocusAreas = Array.Empty<string>(),
                Message = "Great job! Your performance looks solid. Keep up the good work."
            });
        }

        return JsonSerializer.Serialize(new
        {
            FocusAreas = weakTopicGroups.Select(g => g.Key.ToString()).ToList(),
            Message = string.Join(" ", recommendations)
        });
    }
}
