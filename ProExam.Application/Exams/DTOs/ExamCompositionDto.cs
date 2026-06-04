namespace ProExam.Application.Exams.DTOs;

public class ExamCompositionDto
{
    public Guid TopicId { get; set; }
    public string TopicName { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
}
