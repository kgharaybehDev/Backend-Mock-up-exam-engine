using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/admin/testbanks")]
[Authorize(Roles = "Admin")]
public class AdminTestBankController : ControllerBase
{
    private readonly ITestBankService _testBankService;
    private readonly ITestBankRepository _testBankRepository;

    public AdminTestBankController(ITestBankService testBankService, ITestBankRepository testBankRepository)
    {
        _testBankService = testBankService;
        _testBankRepository = testBankRepository;
    }

    [HttpGet]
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

        var all = await _testBankRepository.GetAllAsync();
        var filtered = all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(country))
            filtered = filtered.Where(tb => tb.Country.Contains(country, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(certificationType))
            filtered = filtered.Where(tb => tb.CertificationType.Contains(certificationType, StringComparison.OrdinalIgnoreCase));

        var list = filtered.OrderBy(tb => tb.Name).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(ApiResponse<PagedResult<TestBankDto>>.Ok(new PagedResult<TestBankDto>
        {
            Items = items.Select(tb => new TestBankDto
            {
                Id = tb.Id,
                Name = tb.Name,
                Country = tb.Country,
                CertificationType = tb.CertificationType,
                Description = tb.Description,
                IsActive = tb.IsActive,
                CreatedBy = tb.CreatedBy
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, GetCorrelationId()));
    }

    [HttpGet("{testBankId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TestBankDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null)
            throw new ApiException(404, "Test bank not found.");

        return Ok(ApiResponse<TestBankDto>.Ok(new TestBankDto
        {
            Id = testBank.Id,
            Name = testBank.Name,
            Country = testBank.Country,
            CertificationType = testBank.CertificationType,
            Description = testBank.Description,
            IsActive = testBank.IsActive,
            CreatedBy = testBank.CreatedBy
        }, GetCorrelationId()));
    }

    [HttpPost]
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
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid testBankId)
    {
        var result = await _testBankService.DeleteAsync(testBankId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return NoContent();
    }

    [HttpPatch("{testBankId:guid}/toggle")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleActive(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null)
            throw new ApiException(404, "Test bank not found.");

        testBank.IsActive = !testBank.IsActive;
        _testBankRepository.Update(testBank);
        await _testBankRepository.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            testBankId,
            isActive = testBank.IsActive,
            message = testBank.IsActive ? "Test bank activated." : "Test bank deactivated."
        }, GetCorrelationId()));
    }

    [HttpPatch("{testBankId:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid testBankId)
    {
        var testBank = await _testBankRepository.GetByIdAsync(testBankId);
        if (testBank is null)
            throw new ApiException(404, "Test bank not found.");

        if (testBank.IsActive)
            return Ok(ApiResponse<object>.Ok(new { message = "Test bank is already active." }, GetCorrelationId()));

        testBank.IsActive = true;
        _testBankRepository.Update(testBank);
        await _testBankRepository.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { message = "Test bank restored successfully." }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
