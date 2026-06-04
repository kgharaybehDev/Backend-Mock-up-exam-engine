using ProExam.Domain.Enums;

namespace ProExam.Domain.Entities;

public class QuestionAttachment
{
    public Guid Id { get; set; }
    public Guid QuestionId { get; set; }
    public string FilePathUrl { get; set; } = string.Empty;
    public AttachmentFileType FileType { get; set; }
    public int DisplayOrder { get; set; }
    public string? AltText { get; set; }
    public string? LanguageCode { get; set; } = "en";
}
