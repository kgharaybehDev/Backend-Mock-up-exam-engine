using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Models;
using ProExam.Application.Admin.DTOs;
using ProExam.Application.Common.Models;
using ProExam.Application.TestBanks.DTOs;
using ProExam.Application.TestBanks.Interfaces;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/admin/topics")]
[Authorize(Roles = "Admin")]
public class AdminTopicController : ControllerBase
{
    private readonly ITopicService _topicService;
    private readonly ITopicRepository _topicRepository;

    public AdminTopicController(ITopicService topicService, ITopicRepository topicRepository)
    {
        _topicService = topicService;
        _topicRepository = topicRepository;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TopicDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? testBankId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var allTopics = await _topicRepository.GetAllAsync();
        var filtered = testBankId.HasValue
            ? allTopics.Where(t => t.TestBankId == testBankId.Value)
            : allTopics;
        var sorted = filtered.OrderBy(t => t.Name).ToList();
        var count = sorted.Count;
        var pageItems = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(ApiResponse<PagedResult<TopicDto>>.Ok(new PagedResult<TopicDto>
        {
            Items = pageItems.Select(t => new TopicDto
            {
                Id = t.Id,
                TestBankId = t.TestBankId,
                Name = t.Name,
                Description = t.Description,
                TotalQuestions = t.TotalQuestions,
                IsActive = t.IsActive
            }).ToList(),
            TotalCount = count,
            Page = page,
            PageSize = pageSize
        }, GetCorrelationId()));
    }

    [HttpGet("{topicId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TopicDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid topicId)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            throw new ApiException(404, "Topic not found.");

        return Ok(ApiResponse<TopicDto>.Ok(new TopicDto
        {
            Id = topic.Id,
            TestBankId = topic.TestBankId,
            Name = topic.Name,
            Description = topic.Description,
            TotalQuestions = topic.TotalQuestions,
            IsActive = topic.IsActive
        }, GetCorrelationId()));
    }

    [HttpGet("~/api/v1/admin/testbanks/{testBankId:guid}/topics")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TopicDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTopicsByTestBank(
        Guid testBankId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var all = await _topicRepository.GetAllAsync();
        var filtered = all.Where(t => t.TestBankId == testBankId);
        var sorted = filtered.OrderBy(t => t.Name).ToList();
        var totalCount = sorted.Count;
        var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(ApiResponse<PagedResult<TopicDto>>.Ok(new PagedResult<TopicDto>
        {
            Items = items.Select(t => new TopicDto
            {
                Id = t.Id,
                TestBankId = t.TestBankId,
                Name = t.Name,
                Description = t.Description,
                TotalQuestions = t.TotalQuestions,
                IsActive = t.IsActive
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, GetCorrelationId()));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TopicDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] AdminCreateTopicDto dto)
    {
        var createDto = new CreateTopicDto { Name = dto.Name, Description = dto.Description };
        var result = await _topicService.CreateAsync(dto.TestBankId, createDto);

        if (!result.IsSuccess)
        {
            if (result.Error!.Contains("not found", StringComparison.OrdinalIgnoreCase))
                throw new ApiException(404, result.Error);
            throw new ApiException(409, result.Error);
        }

        return Created(string.Empty, ApiResponse<TopicDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{topicId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TopicDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid topicId, [FromBody] UpdateTopicDto dto)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            throw new ApiException(404, "Topic not found.");

        var result = await _topicService.UpdateAsync(topic.TestBankId, topicId, dto);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<TopicDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpDelete("{topicId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid topicId)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null || !topic.IsActive)
            throw new ApiException(404, "Topic not found.");

        var result = await _topicService.DeleteAsync(topic.TestBankId, topicId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return NoContent();
    }

    [HttpPatch("{topicId:guid}/toggle")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleActive(Guid topicId)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            throw new ApiException(404, "Topic not found.");

        topic.IsActive = !topic.IsActive;
        _topicRepository.Update(topic);
        await _topicRepository.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            topicId,
            isActive = topic.IsActive,
            message = topic.IsActive ? "Topic activated." : "Topic deactivated."
        }, GetCorrelationId()));
    }

    [HttpPatch("{topicId:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid topicId)
    {
        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            throw new ApiException(404, "Topic not found.");

        if (topic.IsActive)
            return Ok(ApiResponse<object>.Ok(new { message = "Topic is already active." }, GetCorrelationId()));

        topic.IsActive = true;
        _topicRepository.Update(topic);
        await _topicRepository.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { message = "Topic restored successfully." }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
