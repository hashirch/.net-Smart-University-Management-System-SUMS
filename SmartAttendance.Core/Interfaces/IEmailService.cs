using System.Threading.Tasks;
using SmartAttendance.Core.Entities;

namespace SmartAttendance.Core.Interfaces
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string recipientEmail, string subject, string body);
        Task<bool> SendAttendanceWarningAsync(string recipientEmail, string studentName, string courseName, double attendancePercentage);
        Task<SmtpSettings> GetSmtpSettingsAsync();
        Task SaveSmtpSettingsAsync(SmtpSettings settings);
    }
}
