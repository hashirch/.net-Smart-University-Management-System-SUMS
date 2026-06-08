using System.Collections.Generic;

namespace SmartAttendance.Core.Entities
{
    public class Course
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public int? TeacherId { get; set; }
        public int Semester { get; set; }
        
        // Course management
        public int Capacity { get; set; } = 40;
        public string ScheduleDay { get; set; } = string.Empty; // e.g. "Monday"
        public string ScheduleTime { get; set; } = string.Empty; // e.g. "09:00 AM - 10:30 AM"
 
        // Navigation properties
        public virtual Teacher? Teacher { get; set; }
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public virtual ICollection<AttendanceSession> AttendanceSessions { get; set; } = new List<AttendanceSession>();
    }
}
