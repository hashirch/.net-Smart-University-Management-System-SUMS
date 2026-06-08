using System;
using System.Collections.Generic;

namespace SmartAttendance.Core.Entities
{
    public class AttendanceSession
    {
        public int SessionId { get; set; }
        public int CourseId { get; set; }
        public int TeacherId { get; set; }
        public DateTime SessionDate { get; set; } = DateTime.UtcNow.Date;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string QRToken { get; set; } = string.Empty;
        public DateTime ExpiryTime { get; set; }
        public string Status { get; set; } = SessionStatuses.Active; // Active, Ended, Expired

        // Navigation properties
        public virtual Course Course { get; set; } = null!;
        public virtual Teacher Teacher { get; set; } = null!;
        public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }

    public static class SessionStatuses
    {
        public const string Active = "Active";
        public const string Ended = "Ended";
        public const string Expired = "Expired";
    }
}
