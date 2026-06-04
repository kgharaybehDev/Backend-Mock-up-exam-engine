using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Exams.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/exams")]
public class ExamController : ControllerBase
{
    private readonly IExamService _examService;

    public ExamController(IExamService examService)
    {
        _examService = examService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ExamListItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? country,
        [FromQuery] string? certificationType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        Guid? currentUserId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;

        var result = await _examService.GetPublishedExamsAsync(country, certificationType, page, pageSize, currentUserId);

        return Ok(ApiResponse<PagedResult<ExamListItemDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("{examId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ExamDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid examId)
    {
        Guid? currentUserId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;

        var result = await _examService.GetExamByIdAsync(examId, currentUserId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<ExamDetailDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<ExamDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateExamDto dto)
    {
        var userId = User.GetUserId();
        var result = await _examService.CreateExamAsync(dto, userId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("only", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(409, result.Error);
            throw new ApiException(422, result.Error);
        }

        return Created(string.Empty, ApiResponse<ExamDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{examId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<ExamDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid examId, [FromBody] CreateExamDto dto)
    {
        var result = await _examService.UpdateExamAsync(examId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<ExamDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{examId:guid}/publish")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Publish(Guid examId)
    {
        var result = await _examService.PublishExamAsync(examId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { examId, status = "Published" }, GetCorrelationId()));
    }

    [HttpPut("{examId:guid}/archive")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Archive(Guid examId)
    {
        var result = await _examService.ArchiveExamAsync(examId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { examId, status = "Archived" }, GetCorrelationId()));
    }

    [HttpDelete("{examId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid examId)
    {
        var result = await _examService.DeleteExamAsync(examId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return NoContent();
    }

    [HttpGet("{examId:guid}/attempts")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AttemptSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttempts(
        Guid examId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var result = await _examService.GetExamAttemptsAsync(examId, status, page, pageSize);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<PagedResult<AttemptSummaryDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
