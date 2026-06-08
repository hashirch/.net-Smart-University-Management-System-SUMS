using System;

namespace SmartAttendance.Core.Entities
{
    public class EmailLog
    {
        public int EmailLogId { get; set; }
        public string RecipientEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime SentDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = string.Empty; // e.g. Sent, Failed
        public string? ErrorMessage { get; set; }
    }
}
