namespace ProExam.Application.Common.Interfaces;

public interface IDateTimeService
{
    DateTimeOffset Now { get; }
    DateTimeOffset UtcNow { get; }
}
