namespace ProExam.Application.Exams.DTOs;

public class AttemptStartDto
{
    public Guid AttemptId { get; set; }
    public Guid ExamId { get; set; }
    public string ExamTitle { get; set; } = string.Empty;
    public string NavigationType { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int DurationSeconds { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public List<AttemptQuestionDto> Questions { get; set; } = new();
}

public class AttemptQuestionDto
{
    public Guid AttemptQuestionId { get; set; }
    public int OrderIndex { get; set; }
    public string QuestionBody { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "MultipleChoice";
    public List<QuestionOptionDto> Options { get; set; } = new();
    public List<AttemptAttachmentDto> Attachments { get; set; } = new();
}

public class QuestionOptionDto
{
    public string OptionLetter { get; set; } = string.Empty;
    public string OptionText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class AttemptAttachmentDto
{
    public string FilePathUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public string? AltText { get; set; }
    public string? LanguageCode { get; set; }
}
