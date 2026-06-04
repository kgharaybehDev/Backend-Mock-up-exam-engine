using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.Payments.DTOs;
using ProExam.Application.Payments.Interfaces;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/payments")]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost("initiate")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<PaymentInitiateResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Initiate([FromBody] PaymentInitRequestDto dto)
    {
        var userId = User.GetUserId();
        var result = await _paymentService.InitiateAsync(userId, dto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            if (result.Error!.Contains("expired", StringComparison.OrdinalIgnoreCase) ||
                result.Error!.Contains("reached") ||
                result.Error!.Contains("not applicable"))
                throw new ApiException(409, result.Error);
            throw new ApiException(422, result.Error);
        }

        return Created(string.Empty, ApiResponse<PaymentInitiateResultDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Webhook()
    {
        var signatureHeader = HttpContext.Request.Headers["X-HyperPay-Signature"].FirstOrDefault() ?? string.Empty;

        var body = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var dto = System.Text.Json.JsonSerializer.Deserialize<WebhookRequestDto>(body, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (dto is null)
            return Ok(new { received = true });

        var result = await _paymentService.HandleWebhookAsync(dto, signatureHeader);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("signature", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(401, result.Error);
        }

        return Ok(new { received = true });
    }

    [HttpGet("me")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PaymentDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyPayments([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var userId = User.GetUserId();
        var result = await _paymentService.GetUserPaymentsAsync(userId, page, pageSize);

        return Ok(ApiResponse<PagedResult<PaymentDto>>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpGet("{paymentId:guid}")]
    [Authorize(Roles = "Candidate")]
    [ProducesResponseType(typeof(ApiResponse<PaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPaymentById(Guid paymentId)
    {
        var userId = User.GetUserId();
        var result = await _paymentService.GetPaymentByIdAsync(paymentId, userId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<PaymentDto>.Ok(result.Data!, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
