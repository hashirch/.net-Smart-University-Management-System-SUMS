using System;

namespace SmartAttendance.Core.Entities
{
    public class AuditLog
    {
        public int AuditLogId { get; set; }
        public int? UserId { get; set; }
        public string Action { get; set; } = string.Empty; // e.g. Insert, Update, Delete
        public string TableName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string? OldValues { get; set; } // JSON serialized
        public string? NewValues { get; set; } // JSON serialized
        public string? AffectedColumns { get; set; }
    }
}
