using System;
using System.Linq;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MimeKit;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly IUnitOfWork _unitOfWork;

        public EmailService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<SmtpSettings> GetSmtpSettingsAsync()
        {
            var settingsList = await _unitOfWork.SmtpSettings.GetAllAsync();
            var settings = settingsList.FirstOrDefault();

            if (settings == null)
            {
                // Create default SMTP configuration if none exists
                settings = new SmtpSettings
                {
                    Server = "smtp.gmail.com",
                    Port = 587,
                    SenderName = "Smart University Management System",
                    SenderEmail = "noreply@smartattendance.com",
                    Username = "test@gmail.com",
                    Password = "testpassword",
                    EnableSsl = true
                };
                await _unitOfWork.SmtpSettings.AddAsync(settings);
                await _unitOfWork.CompleteAsync();
            }

            return settings;
        }

        public async Task SaveSmtpSettingsAsync(SmtpSettings settings)
        {
            var existingList = await _unitOfWork.SmtpSettings.GetAllAsync();
            var existing = existingList.FirstOrDefault();

            if (existing == null)
            {
                await _unitOfWork.SmtpSettings.AddAsync(settings);
            }
            else
            {
                existing.Server = settings.Server;
                existing.Port = settings.Port;
                existing.SenderName = settings.SenderName;
                existing.SenderEmail = settings.SenderEmail;
                existing.Username = settings.Username;
                existing.Password = settings.Password;
                existing.EnableSsl = settings.EnableSsl;
                _unitOfWork.SmtpSettings.Update(existing);
            }

            await _unitOfWork.CompleteAsync();
        }

        public async Task<bool> SendEmailAsync(string recipientEmail, string subject, string body)
        {
            var log = new EmailLog
            {
                RecipientEmail = recipientEmail,
                Subject = subject,
                Body = body,
                SentDate = DateTime.UtcNow
            };

            try
            {
                var settings = await GetSmtpSettingsAsync();

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
                message.To.Add(new MailboxAddress("", recipientEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder { HtmlBody = body };
                message.Body = bodyBuilder.ToMessageBody();

                using (var client = new SmtpClient())
                {
                    // Ignore SSL validation for local testing/demo if needed
                    client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                    // Set timeout
                    client.Timeout = 10000; // 10 seconds

                    var secureSocketOptions = settings.EnableSsl 
                        ? MailKit.Security.SecureSocketOptions.StartTls 
                        : MailKit.Security.SecureSocketOptions.None;

                    await client.ConnectAsync(settings.Server, settings.Port, secureSocketOptions);

                    if (!string.IsNullOrEmpty(settings.Username) && !string.IsNullOrEmpty(settings.Password))
                    {
                        await client.AuthenticateAsync(settings.Username, settings.Password);
                    }

                    await client.SendAsync(message);
                    await client.DisconnectAsync(true);
                }

                log.Status = "Sent";
                await _unitOfWork.EmailLogs.AddAsync(log);
                await _unitOfWork.CompleteAsync();
                return true;
            }
            catch (Exception ex)
            {
                log.Status = "Failed";
                log.ErrorMessage = ex.Message;
                await _unitOfWork.EmailLogs.AddAsync(log);
                await _unitOfWork.CompleteAsync();
                
                // Print error internally for debug (or use Serilog)
                Console.WriteLine($"SMTP Send Error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendAttendanceWarningAsync(string recipientEmail, string studentName, string courseName, double attendancePercentage)
        {
            string subject = "Attendance Warning Notification";
            string body = $@"
                <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #900C3F; border-radius: 5px; max-width: 600px; margin: auto;'>
                    <div style='background-color: #900C3F; color: white; padding: 15px; border-radius: 5px 5px 0 0; text-align: center;'>
                        <h2>Smart University Management System</h2>
                    </div>
                    <div style='padding: 20px; color: #333;'>
                        <p>Dear <strong>{studentName}</strong>,</p>
                        <p>This is an automated notification to inform you that your attendance in the course <strong>{courseName}</strong> has dropped below the threshold of 75%.</p>
                        
                        <div style='background-color: #fce8e6; border-left: 5px solid #d93025; padding: 15px; margin: 15px 0;'>
                            <p style='margin: 0; font-size: 16px;'>Current Attendance Percentage: <strong style='color: #d93025;'>{attendancePercentage:F1}%</strong></p>
                        </div>

                        <p style='color: #d93025; font-weight: bold;'>Please attend upcoming classes to improve your attendance and avoid examination shortages or penalties.</p>
                        <p>If you believe this is in error, please contact your course instructor.</p>
                    </div>
                    <div style='border-top: 1px solid #eee; padding-top: 15px; font-size: 12px; color: #777; text-align: center;'>
                        <p>This is an automated email. Please do not reply directly to this message.</p>
                    </div>
                </div>";

            return await SendEmailAsync(recipientEmail, subject, body);
        }
    }
}
