namespace ProExam.Application.Exams.DTOs;

public class QuestionProgressDto
{
    public Guid AttemptQuestionId { get; set; }
    public int OrderIndex { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsFlagged { get; set; }
}
