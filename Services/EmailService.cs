using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using LabReserve.Models;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using Azure.Identity;
using Azure.Core;
using Microsoft.Extensions.Configuration;

namespace LabReserve.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly IConfiguration _configuration;

    public EmailService(IOptions<EmailSettings> emailSettings, IConfiguration configuration)
    {
        _emailSettings = emailSettings.Value;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var builder = new BodyBuilder { HtmlBody = body };
            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            
            // Connect
            await client.ConnectAsync(_emailSettings.SmtpServer, _emailSettings.Port, SecureSocketOptions.StartTls);

            // Authenticate
            // Fetch Token using Azure.Identity
            var tenantId = _configuration["AzureAd:TenantId"];
            var clientId = _configuration["AzureAd:ClientId"];
            var clientSecret = _configuration["AzureAd:ClientSecret"];
            var senderEmail = _emailSettings.SenderEmail; // Use sender email as username

            if (!string.IsNullOrEmpty(tenantId) && !string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret))
            {
                var credential = new ClientSecretCredential(tenantId, clientId, clientSecret);
                var tokenRequestContext = new TokenRequestContext(new[] { "https://outlook.office365.com/.default" });
                var tokenResult = await credential.GetTokenAsync(tokenRequestContext);

                var oauth2 = new SaslMechanismOAuth2(senderEmail, tokenResult.Token);
                await client.AuthenticateAsync(oauth2);
            }
            else
            {
                // Fallback (though ideally we should fail if auth is missing)
                await client.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password);
            }

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending email: {ex.Message}");
        }
    }
    public string GetEmailTemplate(string title, string recipientName, string content)
    {
        return $@"
                <div style='
                    max-width:600px;
                    margin:0 auto;
                    font-family:Arial, Helvetica, sans-serif;
                    background-color:#f4f6f8;
                    padding:30px;
                    text-align:center;
                '>
                    <div style='
                        background-color:#ffffff;
                        padding:30px;
                        border-radius:8px;
                        box-shadow:0 0 10px rgba(0,0,0,0.1);
                    '>
                        <h1 style='color:#2c3e50;'>{title}</h1>

                        <p style='font-size:16px; color:#333;'>
                            Hola <strong>{recipientName}</strong>,
                        </p>

                        <div style='font-size:15px; color:#555; text-align:left; line-height:1.6;'>
                            {content}
                        </div>

                        <hr style='margin:30px 0; border:none; border-top:1px solid #ddd;' />

                        <p style='font-size:12px; color:#999;'>
                            © {DateTime.Now.Year} LabReserve<br />
                            Este correo fue generado automáticamente, por favor no respondas a este mensaje.
                        </p>
                    </div>
                </div>";
    }
}
