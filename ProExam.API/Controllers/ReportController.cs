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
            totalTimeSeconds = report.TotalTimeSeconds,
            completedAt = report.CompletedAt,
            topicBreakdowns = report.TopicBreakdowns.Select(t => new
            {
                topicName = t.TopicName,
                correctCount = t.CorrectCount,
                incorrectCount = t.IncorrectCount,
                scorePercent = t.ScorePercent,
                timeSpentSeconds = t.TimeSpentSeconds
            }),
            flaggedQuestions = report.FlaggedQuestions.Select(f => new
            {
                orderIndex = f.OrderIndex,
                questionBody = f.QuestionBody,
                correctAnswer = f.CorrectAnswer,
                explanation = f.Explanation
            }),
            generatedAt = report.GeneratedAt
        };

        return Ok(ApiResponse<object>.Ok(data, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
