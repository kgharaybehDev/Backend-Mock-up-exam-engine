namespace ProExam.Application.Exams.DTOs;

public class AttemptResumeDto
{
    public Guid AttemptId { get; set; }
    public Guid ExamId { get; set; }
    public string NavigationType { get; set; } = string.Empty;
    public int RemainingSeconds { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<ResumeQuestionDto> Questions { get; set; } = new();
}

public class ResumeQuestionDto
{
    public Guid AttemptQuestionId { get; set; }
    public int OrderIndex { get; set; }
    public string QuestionBody { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "MultipleChoice";
    public List<QuestionOptionDto> Options { get; set; } = new();
    public List<AttemptAttachmentDto> Attachments { get; set; } = new();
    public string? SavedAnswer { get; set; }
    public bool IsFlagged { get; set; }
}
