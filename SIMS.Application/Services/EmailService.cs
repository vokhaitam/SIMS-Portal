using Microsoft.Extensions.Logging;
using SIMS.Application.Interfaces;

namespace SIMS.Application.Services;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string body)
    {
        _logger.LogInformation("SIMS EMAIL NOTIFICATION -> To: {ToEmail} | Subject: {Subject} | Body: {Body}", toEmail, subject, body);
        Console.WriteLine($"[SIMS EMAIL SERVICE] To: {toEmail} | Subject: {subject} | Body: {body}");
        return Task.CompletedTask;
    }
}
