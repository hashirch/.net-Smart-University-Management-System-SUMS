using System;

namespace SmartAttendance.Core.Entities
{
    public class AttendanceRecord
    {
        public int AttendanceId { get; set; }
        public int StudentId { get; set; }
        public int SessionId { get; set; }
        public DateTime AttendanceDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = AttendanceStatuses.Absent;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
        public virtual AttendanceSession Session { get; set; } = null!;
    }

    public static class AttendanceStatuses
    {
        public const string Present = "Present";
        public const string Absent = "Absent";
        public const string Late = "Late";
    }
}
