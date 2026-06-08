using System.Collections.Generic;

namespace SmartAttendance.Core.Entities
{
    public class Teacher
    {
        public int TeacherId { get; set; } // Matches User.Id (1-to-1)
        public int DepartmentId { get; set; }

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Department Department { get; set; } = null!;
        public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
        public virtual ICollection<AttendanceSession> AttendanceSessions { get; set; } = new List<AttendanceSession>();
    }
}
