using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Exams.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
public class AttemptController : ControllerBase
{
    private readonly IAttemptService _attemptService;

    public AttemptController(IAttemptService attemptService)
    {
        _attemptService = attemptService;
    }

    [HttpPost("api/v1/exams/{examId:guid}/start")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<AttemptStartDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(Guid examId)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.StartExamAsync(examId, candidateId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
                result.Error!.Contains("not available", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("purchased", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Created(string.Empty, ApiResponse<AttemptStartDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("api/v1/exams/{attemptId:guid}/resume")]
    [HttpGet("api/v1/attempts/{attemptId:guid}")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<AttemptResumeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resume(Guid attemptId)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.ResumeAttemptAsync(attemptId, candidateId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<AttemptResumeDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("api/v1/exams/{attemptId:guid}/progress")]
    [HttpGet("api/v1/attempts/{attemptId:guid}/progress")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<List<QuestionProgressDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProgress(Guid attemptId)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.GetQuestionProgressAsync(attemptId, candidateId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(400, result.Error);
        }

        return Ok(ApiResponse<List<QuestionProgressDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("api/v1/exams/{attemptId:guid}/questions/{attemptQuestionId:guid}/answer")]
    [HttpPut("api/v1/attempts/{attemptId:guid}/questions/{attemptQuestionId:guid}/answer")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SaveAnswer(Guid attemptId, Guid attemptQuestionId, [FromBody] AutosaveRequestDto dto)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.AutosaveAnswerAsync(attemptId, attemptQuestionId, candidateId, dto.AnswerText);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { saved = true, attemptQuestionId }, GetCorrelationId()));
    }

    [HttpPost("api/v1/exams/{attemptId:guid}/autosave")]
    [HttpPost("api/v1/attempts/{attemptId:guid}/autosave")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Autosave(Guid attemptId, [FromBody] BulkAutosaveRequestDto dto)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.BulkAutosaveAnswersAsync(attemptId, candidateId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { saved = true, count = dto.Answers.Count }, GetCorrelationId()));
    }

    [HttpPost("api/v1/exams/{attemptId:guid}/flag")]
    [HttpPut("api/v1/exams/{attemptId:guid}/questions/{attemptQuestionId:guid}/flag")]
    [HttpPut("api/v1/attempts/{attemptId:guid}/questions/{attemptQuestionId:guid}/flag")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Flag(Guid attemptId, Guid? attemptQuestionId, [FromBody] FlagRequestDto dto)
    {
        var candidateId = User.GetUserId();
        var resolvedId = attemptQuestionId ?? dto.AttemptQuestionId;
        if (resolvedId is null)
            throw new ApiException(400, "AttemptQuestionId is required.");
        var result = await _attemptService.FlagQuestionAsync(attemptId, resolvedId.Value, candidateId, dto.IsFlagged);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { attemptQuestionId = resolvedId, isFlagged = dto.IsFlagged }, GetCorrelationId()));
    }

    [HttpPost("api/v1/exams/{attemptId:guid}/submit")]
    [HttpPost("api/v1/attempts/{attemptId:guid}/submit")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<AttemptSubmitResultDto>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Submit(Guid attemptId, [FromBody] SubmitFinalDto dto)
    {
        var candidateId = User.GetUserId();
        var result = await _attemptService.SubmitAttemptAsync(attemptId, candidateId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("permission", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            if (result.Error!.Contains("abandoned", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(409, result.Error);
            if (result.Error!.Contains("already been submitted", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(409, result.Error);
            throw new ApiException(422, result.Error);
        }

        return Accepted(ApiResponse<AttemptSubmitResultDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost("api/v1/exams/{attemptId:guid}/abandon")]
    [HttpPost("api/v1/attempts/{attemptId:guid}/abandon")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Abandon(Guid attemptId)
    {
        var result = await _attemptService.AbandonAttemptAsync(attemptId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { status = "Abandoned" }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
