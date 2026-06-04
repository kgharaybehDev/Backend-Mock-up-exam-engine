using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.Questions.DTOs;
using ProExam.Application.Questions.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
public class QuestionController : ControllerBase
{
    private readonly IQuestionService _questionService;

    public QuestionController(IQuestionService questionService)
    {
        _questionService = questionService;
    }

    [HttpGet("api/v1/topics/{topicId:guid}/questions")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<QuestionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByTopic(
        Guid topicId,
        [FromQuery] int? difficulty,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool includeInactive = false)
    {
        if (pageSize > 50) pageSize = 50;
        var isAdmin = User.IsInRole("Admin");
        var result = await _questionService.GetByTopicIdAsync(topicId, difficulty, page, pageSize, includeInactive, isAdmin);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<PagedResult<QuestionDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("api/v1/questions/{questionId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid questionId)
    {
        var result = await _questionService.GetByIdAsync(questionId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        var q = result.Data!;
        var data = new
        {
            questionId = q.Id,
            topicId = q.TopicId,
            topicName = q.TopicName,
            expertId = (Guid?)null,
            body = q.Body,
            difficultyLevel = q.DifficultyLevel,
            isActive = q.IsActive,
            answer = new
            {
                answerId = (Guid?)null,
                correctAnswer = q.CorrectAnswer,
                explanation = q.Explanation
            },
            attachments = q.Attachments.Select(a => new
            {
                attachmentId = a.Id,
                filePathUrl = a.FilePathUrl,
                fileType = a.FileType.ToString(),
                displayOrder = a.DisplayOrder,
                altText = a.AltText,
                languageCode = a.LanguageCode
            }),
            createdAt = (DateTimeOffset?)null
        };

        return Ok(ApiResponse<object>.Ok(data, GetCorrelationId()));
    }

    [HttpPost("api/v1/topics/{topicId:guid}/questions")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<QuestionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(Guid topicId, [FromBody] CreateQuestionDto dto)
    {
        dto.TopicId = topicId;
        var expertId = User.GetUserId();
        var result = await _questionService.CreateAsync(dto, expertId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Created(string.Empty, ApiResponse<QuestionDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("api/v1/questions/{questionId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<QuestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid questionId, [FromBody] CreateQuestionDto dto)
    {
        var result = await _questionService.UpdateAsync(questionId, dto);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<QuestionDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpDelete("api/v1/questions/{questionId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SoftDelete(Guid questionId)
    {
        var result = await _questionService.SoftDeleteAsync(questionId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return NoContent();
    }

    [HttpPost("api/v1/questions/{questionId:guid}/attachments")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<QuestionAttachmentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddAttachment(Guid questionId, [FromBody] CreateAttachmentDto dto)
    {
        var result = await _questionService.AddAttachmentAsync(questionId, dto);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Created(string.Empty, ApiResponse<QuestionAttachmentDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpDelete("api/v1/questions/{questionId:guid}/attachments/{attachmentId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveAttachment(Guid questionId, Guid attachmentId)
    {
        var result = await _questionService.RemoveAttachmentAsync(questionId, attachmentId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(403, result.Error);
        }

        return NoContent();
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
