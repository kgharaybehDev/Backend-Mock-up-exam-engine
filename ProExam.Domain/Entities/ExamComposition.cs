namespace ProExam.Domain.Entities;

public class ExamComposition
{
    public Guid Id { get; set; }
    public Guid ExamId { get; set; }
    public Guid TopicId { get; set; }
    public int QuestionCount { get; set; }
}
