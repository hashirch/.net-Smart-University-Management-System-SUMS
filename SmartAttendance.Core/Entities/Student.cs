using System.Collections.Generic;

namespace SmartAttendance.Core.Entities
{
    public class Student
    {
        public int StudentId { get; set; } // Matches User.Id (1-to-1)
        public string RollNumber { get; set; } = string.Empty;
        public int Semester { get; set; }
        public int ProgramId { get; set; }
        public int DepartmentId { get; set; }
        
        // Extended Profile Fields
        public string Address { get; set; } = string.Empty;
        public string EmergencyContactName { get; set; } = string.Empty;
        public string EmergencyContactPhone { get; set; } = string.Empty;
        public bool BioDataVerified { get; set; } = false;
        
        // Advisor Reference
        public int? AdvisorId { get; set; }

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Program Program { get; set; } = null!;
        public virtual Department Department { get; set; } = null!;
        public virtual Teacher? Advisor { get; set; }
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
}
