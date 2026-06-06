using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProExam.API.Exceptions;
using ProExam.API.Extensions;
using ProExam.API.Models;
using ProExam.Application.Common.Models;
using ProExam.Application.Questions.DTOs;
using ProExam.Application.Questions.Interfaces;
using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;

namespace ProExam.API.Controllers;

[ApiController]
[Route("api/v1/admin/questions")]
[Authorize(Roles = "Admin")]
public class AdminQuestionController : ControllerBase
{
    private readonly IQuestionService _questionService;
    private readonly IQuestionRepository _questionRepository;
    private readonly ITopicRepository _topicRepository;
    private readonly IQuestionOptionRepository _optionRepository;

    public AdminQuestionController(
        IQuestionService questionService,
        IQuestionRepository questionRepository,
        ITopicRepository topicRepository,
        IQuestionOptionRepository optionRepository)
    {
        _questionService = questionService;
        _questionRepository = questionRepository;
        _topicRepository = topicRepository;
        _optionRepository = optionRepository;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<QuestionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? topicId,
        [FromQuery] int? difficulty,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var all = await _questionRepository.GetAllAsync();
        var filtered = all.AsEnumerable();

        if (topicId.HasValue)
            filtered = filtered.Where(q => q.TopicId == topicId.Value);

        if (difficulty.HasValue)
            filtered = filtered.Where(q => q.DifficultyLevel == difficulty.Value);

        var list = filtered.OrderByDescending(q => q.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var questionIds = items.Select(q => q.Id).ToList();
        var allOptions = (await _optionRepository.GetByQuestionIdsAsync(questionIds)).ToList();

        var dtos = new List<QuestionDto>();
        foreach (var q in items)
        {
            var topic = await _topicRepository.GetByIdAsync(q.TopicId);
            dtos.Add(new QuestionDto
            {
                Id = q.Id,
                TopicId = q.TopicId,
                TopicName = topic?.Name ?? string.Empty,
                Body = q.Body,
                DifficultyLevel = q.DifficultyLevel,
                IsActive = q.IsActive,
                CorrectAnswer = q.CorrectAnswer,
                Explanation = q.Explanation,
                Options = allOptions.Where(o => o.QuestionId == q.Id).Select(o => new QuestionOptionDto
                {
                    Id = o.Id,
                    OptionLetter = o.OptionLetter,
                    OptionText = o.OptionText,
                    IsCorrect = o.IsCorrect,
                    DisplayOrder = o.DisplayOrder
                }).ToList()
            });
        }

        return Ok(ApiResponse<PagedResult<QuestionDto>>.Ok(new PagedResult<QuestionDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, GetCorrelationId()));
    }

    [HttpGet("by-topic/{topicId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<QuestionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByTopic(
        Guid topicId,
        [FromQuery] int? difficulty,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (pageSize > 50) pageSize = 50;

        var topic = await _topicRepository.GetByIdAsync(topicId);
        if (topic is null)
            throw new ApiException(404, "Topic not found.");

        var all = await _questionRepository.GetByTopicIdAsync(topicId);
        var filtered = all.AsEnumerable();

        if (difficulty.HasValue)
            filtered = filtered.Where(q => q.DifficultyLevel == difficulty.Value);

        var list = filtered.OrderByDescending(q => q.CreatedAt).ToList();
        var totalCount = list.Count;
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        var questionIds = items.Select(q => q.Id).ToList();
        var allOptions = (await _optionRepository.GetByQuestionIdsAsync(questionIds)).ToList();

        var dtos = items.Select(q => new QuestionDto
        {
            Id = q.Id,
            TopicId = q.TopicId,
            TopicName = topic.Name,
            Body = q.Body,
            DifficultyLevel = q.DifficultyLevel,
            IsActive = q.IsActive,
            CorrectAnswer = q.CorrectAnswer,
            Explanation = q.Explanation,
            Options = allOptions.Where(o => o.QuestionId == q.Id).Select(o => new QuestionOptionDto
            {
                Id = o.Id,
                OptionLetter = o.OptionLetter,
                OptionText = o.OptionText,
                IsCorrect = o.IsCorrect,
                DisplayOrder = o.DisplayOrder
            }).ToList()
        }).ToList();

        return Ok(ApiResponse<PagedResult<QuestionDto>>.Ok(new PagedResult<QuestionDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        }, GetCorrelationId()));
    }

    [HttpGet("{questionId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<QuestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid questionId)
    {
        var result = await _questionService.GetByIdAsync(questionId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Ok(ApiResponse<QuestionDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<QuestionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create([FromBody] CreateQuestionDto dto)
    {
        var expertId = User.GetUserId();
        var result = await _questionService.CreateAsync(dto, expertId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return Created(string.Empty, ApiResponse<QuestionDto>.Ok(result.Data!, GetCorrelationId()));
    }

    [HttpPut("{questionId:guid}")]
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

    [HttpDelete("{questionId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid questionId)
    {
        var result = await _questionService.SoftDeleteAsync(questionId);

        if (!result.IsSuccess)
            throw new ApiException(404, result.Error!);

        return NoContent();
    }

    [HttpPatch("{questionId:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Restore(Guid questionId)
    {
        var question = await _questionRepository.GetByIdAsync(questionId);
        if (question is null)
            throw new ApiException(404, "Question not found.");

        if (question.IsActive)
            return Ok(ApiResponse<object>.Ok(new { message = "Question is already active." }, GetCorrelationId()));

        question.IsActive = true;
        _questionRepository.Update(question);
        await _questionRepository.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { message = "Question restored successfully." }, GetCorrelationId()));
    }

    private string? GetCorrelationId()
        => HttpContext.Items["CorrelationId"]?.ToString();
}
