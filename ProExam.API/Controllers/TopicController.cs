using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/test-banks/{testBankId:guid}/topics")]
public class TopicController : ControllerBase
{
    private readonly ITopicService _topicService;
    private readonly ITestBankService _testBankService;

    public TopicController(ITopicService topicService, ITestBankService testBankService)
    {
        _topicService = topicService;
        _testBankService = testBankService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAll(Guid testBankId)
    {
        var result = await _topicService.GetByTestBankIdAsync(testBankId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        var data = result.Data!.Select(t => new
        {
            topicId = t.Id,
            name = t.Name,
            totalQuestions = t.TotalQuestions
        });

        return Ok(ApiResponse<object>.Ok(data, GetCorrelationId()));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<TopicDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(Guid testBankId, [FromBody] CreateTopicDto dto)
    {
        var result = await _topicService.CreateAsync(testBankId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Created(string.Empty, ApiResponse<TopicDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{topicId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<TopicDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid testBankId, Guid topicId, [FromBody] UpdateTopicDto dto)
    {
        var result = await _topicService.UpdateAsync(testBankId, topicId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Ok(ApiResponse<TopicDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpDelete("{topicId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid testBankId, Guid topicId)
    {
        var result = await _topicService.DeleteAsync(testBankId, topicId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return NoContent();
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
