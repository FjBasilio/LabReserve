using System.Threading.Tasks;

namespace LabReserve.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    string GetEmailTemplate(string title, string recipientName, string content);
}
