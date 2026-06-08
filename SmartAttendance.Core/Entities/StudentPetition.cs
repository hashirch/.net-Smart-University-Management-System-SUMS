using System;

namespace SmartAttendance.Core.Entities
{
    public class StudentPetition
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string PetitionType { get; set; } = string.Empty; // "CourseWithdrawal", "SemesterWithdrawal", "ProgramTransfer", "General"
        public string Details { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // "Pending", "ApprovedByInstructor", "ApprovedByHoD", "ApprovedByDean", "Approved", "Rejected"
        public string? Comments { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
    }
}
