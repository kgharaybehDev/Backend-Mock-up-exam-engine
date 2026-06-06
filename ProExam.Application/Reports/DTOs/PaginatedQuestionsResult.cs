namespace ProExam.Application.Reports.DTOs;

public class PaginatedQuestionsResult
{
    public List<PerQuestionDetailDto> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
}
