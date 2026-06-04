using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/test-banks")]
public class TestBankController : ControllerBase
{
    private readonly ITestBankService _testBankService;
    private readonly ITopicService _topicService;

    public TestBankController(ITestBankService testBankService, ITopicService topicService)
    {
        _testBankService = testBankService;
        _topicService = topicService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TestBankDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? country,
        [FromQuery] string? certificationType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;
        var result = await _testBankService.GetAllAsync(country, certificationType, page, pageSize);
        return Ok(ApiResponse<PagedResult<TestBankDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("{testBankId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid testBankId)
    {
        var result = await _testBankService.GetByIdAsync(testBankId);
        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        var topicsResult = await _testBankService.GetTopicsAsync(testBankId);

        var data = new
        {
            testBankId = result.Data!.Id,
            name = result.Data.Name,
            country = result.Data.Country,
            certificationType = result.Data.CertificationType,
            description = result.Data.Description,
            topics = topicsResult.Data?.Select(t => new
            {
                topicId = t.Id,
                name = t.Name,
                totalQuestions = t.TotalQuestions
            }),
            createdAt = (DateTimeOffset?)null
        };

        return Ok(ApiResponse<object>.Ok(data, GetCorrelationId()));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<TestBankDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateTestBankDto dto)
    {
        var userId = User.GetUserId();
        var result = await _testBankService.CreateAsync(dto, userId);

        if (!result.IsSuccess)
            throw new ApiException(409, result.Error!);

        return Created(string.Empty, ApiResponse<TestBankDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{testBankId:guid}")]
    [Authorize(Roles = "Admin,Expert")]
    [ProducesResponseType(typeof(ApiResponse<TestBankDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid testBankId, [FromBody] UpdateTestBankDto dto)
    {
        var result = await _testBankService.UpdateAsync(testBankId, dto);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<TestBankDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpDelete("{testBankId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid testBankId)
    {
        var result = await _testBankService.DeleteAsync(testBankId);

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
