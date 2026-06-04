using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Admin.DTOs;
using ProExam.Application.Admin.Interfaces;
using ProExam.Application.Common.Models;
using ProExam.Application.Exams.DTOs;
using ProExam.Application.Payments.DTOs;
using ProExam.Application.Payments.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IPaymentService _paymentService;

    public AdminController(IAdminService adminService, IPaymentService paymentService)
    {
        _adminService = adminService;
        _paymentService = paymentService;
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<UserManagementDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int? role,
        [FromQuery] string? accountStatus,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var result = await _adminService.GetUsersAsync(role, accountStatus, search, page, pageSize);

        return Ok(ApiResponse<PagedResult<UserManagementDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("users/{userId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<UserManagementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid userId)
    {
        var result = await _adminService.GetUserByIdAsync(userId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<UserManagementDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("users/{userId:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateUserStatus(Guid userId, [FromBody] UpdateUserStatusDto dto)
    {
        var adminUserId = User.GetUserId();
        var result = await _adminService.UpdateUserStatusAsync(userId, dto.AccountStatus, dto.Reason, adminUserId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("cannot disable", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(403, result.Error);
            throw new ApiException(422, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { userId, accountStatus = dto.AccountStatus }, GetCorrelationId()));
    }

    [HttpGet("users/{userId:guid}/attempts")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AttemptSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserAttempts(Guid userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var result = await _adminService.GetUserAttemptsAsync(userId, page, pageSize);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<PagedResult<AttemptSummaryDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("payments")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PaymentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPayments(
        [FromQuery] string? status,
        [FromQuery] Guid? candidateId,
        [FromQuery] Guid? examId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var result = await _paymentService.GetUserPaymentsAsync(candidateId ?? Guid.Empty, page, pageSize);

        return Ok(ApiResponse<PagedResult<PaymentDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("audit-logs")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AuditLogDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] Guid? userId,
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] string? actionType,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (pageSize > 50) pageSize = 50;

        var result = await _adminService.GetAuditLogsAsync(userId, entityType, entityId, actionType, from, to, page, pageSize);

        return Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("audit-logs/{logId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuditLogById(Guid logId)
    {
        var result = await _adminService.GetAuditLogByIdAsync(logId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<AuditLogDto>.Ok(result.Data!, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
