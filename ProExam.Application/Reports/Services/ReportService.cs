using ProExam.Application.Common.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Reports.DTOs;
using ProExam.Application.Reports.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.Application.Reports.Services;

public class ReportService : IReportService
{
    private readonly IExamReportRepository _examReportRepository;
    private readonly IExamAttemptRepository _examAttemptRepository;
    private readonly IAttemptQuestionRepository _attemptQuestionRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IQuestionRepository _questionRepository;
    private readonly IQuestionAttachmentRepository _questionAttachmentRepository;
    private readonly IExamRepository _examRepository;
    private readonly IUserRepository _userRepository;
    private readonly IDateTimeService _dateTimeService;

    public ReportService(
        IExamReportRepository examReportRepository,
        IExamAttemptRepository examAttemptRepository,
        IAttemptQuestionRepository attemptQuestionRepository,
        ITopicRepository topicRepository,
        IQuestionRepository questionRepository,
        IQuestionAttachmentRepository questionAttachmentRepository,
        IExamRepository examRepository,
        IUserRepository userRepository,
        IDateTimeService dateTimeService)
    {
        _examReportRepository = examReportRepository;
        _examAttemptRepository = examAttemptRepository;
        _attemptQuestionRepository = attemptQuestionRepository;
        _topicRepository = topicRepository;
        _questionRepository = questionRepository;
        _questionAttachmentRepository = questionAttachmentRepository;
        _examRepository = examRepository;
        _userRepository = userRepository;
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

        var attemptQuestions = (await _attemptQuestionRepository.GetByExamAttemptIdAsync(attemptId)).ToList();
        var questionTopicMap = await BuildQuestionTopicMapAsync(attemptQuestions);

        var topicGroups = new List<TopicBreakdownDto>();
        foreach (var group in attemptQuestions
            .GroupBy(aq => questionTopicMap.GetValueOrDefault(aq.QuestionId))
            .Where(g => g.Key != Guid.Empty))
        {
            var total = group.Count();
            var correct = group.Count(aq => aq.IsCorrect == true);
            var topic = await _topicRepository.GetByIdAsync(group.Key);

            topicGroups.Add(new TopicBreakdownDto
            {
                TopicName = topic?.Name ?? "Unknown",
                CorrectCount = correct,
                IncorrectCount = total - correct,
                ScorePercent = total > 0 ? Math.Round((decimal)correct / total * 100, 2) : 0,
                TimeSpentSeconds = group.Sum(aq => aq.TimeSpentSeconds)
            });
        }

        var flaggedQuestionDtos = new List<FlaggedQuestionDto>();
        foreach (var aq in attemptQuestions.Where(q => q.IsFlagged))
        {
            var question = await _questionRepository.GetByIdAsync(aq.QuestionId);
            if (question is null) continue;

            flaggedQuestionDtos.Add(new FlaggedQuestionDto
            {
                OrderIndex = aq.OrderIndex,
                QuestionBody = question.Body,
                CorrectAnswer = question.CorrectAnswer,
                Explanation = question.Explanation
            });
        }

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
                TotalTimeSeconds = attempt.TotalTimeSeconds,
                CompletedAt = attempt.CompletedAt,
                TopicBreakdowns = topicGroups,
                FlaggedQuestions = flaggedQuestionDtos,
                Recommendations = report.Recommendations,
                GeneratedAt = report.GeneratedAt
            }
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
        var flaggedQuestionIds = attemptQuestions.Where(aq => aq.IsFlagged).Select(aq => aq.QuestionId).ToList();
        var questionTopicMap = await BuildQuestionTopicMapAsync(attemptQuestions);

        var report = new ExamReport
        {
            Id = Guid.NewGuid(),
            ExamAttemptId = attemptId,
            CandidateId = attempt.CandidateId,
            FlaggedQuestions = System.Text.Json.JsonSerializer.Serialize(flaggedQuestionIds),
            Recommendations = GenerateRecommendations(attemptQuestions, questionTopicMap),
            GeneratedAt = _dateTimeService.UtcNow
        };

        await _examReportRepository.AddAsync(report);
        await _examReportRepository.SaveChangesAsync();
    }

    private async Task<Dictionary<Guid, Guid>> BuildQuestionTopicMapAsync(List<AttemptQuestion> attemptQuestions)
    {
        var questionIds = attemptQuestions.Select(aq => aq.QuestionId).Distinct().ToList();
        var map = new Dictionary<Guid, Guid>();

        foreach (var id in questionIds)
        {
            var question = await _questionRepository.GetByIdAsync(id);
            if (question is not null)
                map[id] = question.TopicId;
        }

        return map;
    }

    private static string? GenerateRecommendations(List<AttemptQuestion> attemptQuestions, Dictionary<Guid, Guid> questionTopicMap)
    {
        var weakTopics = attemptQuestions
            .Where(aq => aq.IsCorrect == false)
            .GroupBy(aq => questionTopicMap.GetValueOrDefault(aq.QuestionId))
            .Where(g => g.Key != Guid.Empty)
            .Select(g => new { TopicId = g.Key, IncorrectCount = g.Count() })
            .OrderByDescending(x => x.IncorrectCount)
            .Take(3)
            .Select(x => x.TopicId.ToString())
            .ToList();

        if (weakTopics.Count == 0)
            return null;

        return System.Text.Json.JsonSerializer.Serialize(new
        {
            FocusAreas = weakTopics,
            Message = "Review the following topics to improve your score."
        });
    }
}
