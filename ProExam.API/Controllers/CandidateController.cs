using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Candidates.DTOs;
using ProExam.Application.Candidates.Interfaces;
using ProExam.Application.Common.Models;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/candidates")]
[Authorize(Roles = "Candidate")]
public class CandidateController : ControllerBase
{
    private readonly ICandidateService _candidateService;

    public CandidateController(ICandidateService candidateService)
    {
        _candidateService = candidateService;
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<CandidateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.GetUserId();
        var result = await _candidateService.GetProfileAsync(userId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<CandidateDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<CandidateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateCandidateDto dto)
    {
        var userId = User.GetUserId();
        var result = await _candidateService.UpdateProfileAsync(userId, dto);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<CandidateDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("me/attempts")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CandidateAttemptDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttempts(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (pageSize > 50)
            pageSize = 50;

        var userId = User.GetUserId();
        var result = await _candidateService.GetAttemptsAsync(userId, status, page, pageSize);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<PagedResult<CandidateAttemptDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
