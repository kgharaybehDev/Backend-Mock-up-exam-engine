using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.Notifications.DTOs;
using ProExam.Application.Notifications.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/notifications")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NotificationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyNotifications(
        [FromQuery] bool? isRead,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var userId = User.GetUserId();
        var result = await _notificationService.GetUserNotificationsAsync(userId, isRead, page, pageSize);

        return Ok(ApiResponse<PagedResult<NotificationDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{notificationId:guid}/read")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid notificationId)
    {
        var userId = User.GetUserId();
        var result = await _notificationService.MarkAsReadAsync(notificationId, userId);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(403, result.Error);
        }

        return Ok(ApiResponse<object>.Ok(new { notificationId, isRead = true, readAt = DateTimeOffset.UtcNow }, GetCorrelationId()));
    }

    [HttpPut("read-all")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.GetUserId();
        var result = await _notificationService.MarkAllAsReadAsync(userId);

        return Ok(ApiResponse<object>.Ok(new { markedCount = result.Data }, GetCorrelationId()));
    }

    [HttpPost("send")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Send([FromBody] SendNotificationDto dto)
    {
        var result = await _notificationService.SendAsync(dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(422, result.Error);
        }

        return Created(string.Empty, ApiResponse<object>.Ok(new { sentCount = result.Data }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
