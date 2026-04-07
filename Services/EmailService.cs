using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace EduFlow.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var smtpSettings = _configuration.GetSection("SmtpSettings");
                var host = smtpSettings["Server"];
                var port = int.Parse(smtpSettings["Port"] ?? "2525");
                var senderEmail = smtpSettings["SenderEmail"];
                var senderName = smtpSettings["SenderName"];
                var username = smtpSettings["Username"];
                var password = smtpSettings["Password"];

                using var client = new SmtpClient(host, port);
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(username, password);
                client.EnableSsl = true; // Or false if local testing without SSL

                var mailMessage = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(to);

                _logger.LogInformation($"Attempting to send email to {to}");
                await client.SendMailAsync(mailMessage); 
                _logger.LogInformation($"Email sent successfully to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email: {ex.ToString()}");
                throw;
            }
        }
    }
}
