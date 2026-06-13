namespace ProExam.Application.Exams.DTOs;

public class FlagRequestDto
{
    public Guid? AttemptQuestionId { get; set; }
    public bool IsFlagged { get; set; }
}
