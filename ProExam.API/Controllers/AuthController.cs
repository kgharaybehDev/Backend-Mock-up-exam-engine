using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Auth.DTOs;
using ProExam.Application.Auth.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [EnableRateLimiting("Auth")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RegisterResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto dto)
    {
        var result = await _authService.RegisterAsync(dto);

        if (!result.IsSuccess)
            throw new ApiException(409, result.Error!);

        return Created(string.Empty, ApiResponse<RegisterResponseDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost("login")]
    [EnableRateLimiting("Auth")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var result = await _authService.LoginAsync(dto);

        if (!result.IsSuccess)
        {
            var error = result.Error!;
            if (error.Contains("disabled", StringComparison.OrdinalIgnoreCase) ||
                error.Contains("suspended", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, error);

            throw new ApiException(401, error);
        }

        return Ok(ApiResponse<LoginResponseDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
    {
        var result = await _authService.RefreshTokenAsync(dto);

        if (!result.IsSuccess)
            throw new ApiException(401, result.Error!);

        return Ok(ApiResponse<RefreshTokenResponseDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequestDto dto)
    {
        var userId = User.GetUserId();
        await _authService.LogoutAsync(userId, dto);

        return NoContent();
    }

    [HttpPost("register-expert")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<RegisterExpertResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterExpert([FromBody] RegisterExpertRequestDto dto)
    {
        var adminUserId = User.GetUserId();
        var result = await _authService.RegisterExpertAsync(dto, adminUserId);

        if (!result.IsSuccess)
            throw new ApiException(409, result.Error!);

        return Created(string.Empty, ApiResponse<RegisterExpertResponseDto>.Ok(result.Data!, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
