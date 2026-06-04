using ProExam.Domain.Interfaces.Services;

namespace ProExam.Infrastructure.ExternalServices.Email;

public class EmailService : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string body)
    {
        Console.WriteLine($"[EmailService] To: {to}, Subject: {subject}");
        return Task.CompletedTask;
    }
}
