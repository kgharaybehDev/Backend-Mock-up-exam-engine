using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Reports.DTOs;
using ProExam.Application.Reports.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/reports")]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("{attemptId:guid}")]
    [Authorize(Roles = "Candidate,Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReport(Guid attemptId)
    {
        var userId = User.GetUserId();
        var result = await _reportService.GetReportByAttemptIdAsync(attemptId, userId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(403, result.Error);
        }

        var queryResult = result.Data!;

        if (queryResult.Status == ReportStatus.Generating)
        {
            return Accepted(ApiResponse<object>.Ok(new
            {
                reportStatus = "generating",
                estimatedWaitSeconds = queryResult.EstimatedWaitSeconds ?? 30
            }, GetCorrelationId()));
        }

        var report = queryResult.Report!;
        var data = new
        {
            reportId = report.ReportId,
            attemptId = report.AttemptId,
            examTitle = report.ExamTitle,
            score = report.Score,
            passed = report.Passed,
            passScore = report.PassScore,
            startedAt = report.StartedAt,
            completedAt = report.CompletedAt,
            totalTimeSeconds = report.TotalTimeSeconds,
            minTimeSeconds = report.MinTimeSeconds,
            maxTimeSeconds = report.MaxTimeSeconds,
            avgTimeSeconds = report.AvgTimeSeconds,
            totalFlaggedCount = report.TotalFlaggedCount,
            avgTimeCorrectAnswersSeconds = report.AvgTimeCorrectAnswersSeconds,
            avgTimeIncorrectAnswersSeconds = report.AvgTimeIncorrectAnswersSeconds,
            topicBreakdowns = report.TopicBreakdowns.Select(t => new
            {
                topicName = t.TopicName,
                correctCount = t.CorrectCount,
                incorrectCount = t.IncorrectCount,
                scorePercent = t.ScorePercent,
                timeSpentSeconds = t.TimeSpentSeconds,
                totalQuestions = t.TotalQuestions
            }),
            difficultyBreakdowns = report.DifficultyBreakdowns.Select(d => new
            {
                level = d.Level,
                levelName = d.LevelName,
                correctCount = d.CorrectCount,
                totalQuestions = d.TotalQuestions,
                scorePercent = d.ScorePercent
            }),
            flaggedQuestions = report.FlaggedQuestions.Select(f => new
            {
                orderIndex = f.OrderIndex,
                questionBody = f.QuestionBody,
                yourAnswer = f.YourAnswer,
                correctAnswer = f.CorrectAnswer,
                explanation = f.Explanation
            }),
            generatedAt = report.GeneratedAt
        };

        return Ok(ApiResponse<object>.Ok(data, GetCorrelationId()));
    }

    [HttpGet("{attemptId:guid}/questions")]
    [Authorize(Roles = "Candidate,Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQuestions(
        Guid attemptId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? status = null)
    {
        var userId = User.GetUserId();
        var result = await _reportService.GetQuestionsByAttemptIdAsync(attemptId, userId, page, pageSize, status);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(403, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new
        {
            items = result.Data!.Items.Select(q => new
            {
                orderIndex = q.OrderIndex,
                questionBody = q.QuestionBody,
                options = q.Options.Select(o => new
                {
                    optionLetter = o.OptionLetter,
                    optionText = o.OptionText,
                    displayOrder = o.DisplayOrder
                }),
                yourAnswer = q.YourAnswer,
                correctAnswer = q.CorrectAnswer,
                timeSpentSeconds = q.TimeSpentSeconds,
                isFlagged = q.IsFlagged,
                isCorrect = q.IsCorrect,
                topicName = q.TopicName,
                explanation = q.Explanation,
                difficultyLevel = q.DifficultyLevel,
                attachments = q.Attachments.Select(a => new
                {
                    filePathUrl = a.FilePathUrl,
                    fileType = a.FileType,
                    displayOrder = a.DisplayOrder,
                    altText = a.AltText,
                    languageCode = a.LanguageCode
                })
            }),
            totalCount = result.Data.TotalCount,
            totalPages = result.Data.TotalPages,
            currentPage = result.Data.CurrentPage,
            pageSize = result.Data.PageSize
        }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
