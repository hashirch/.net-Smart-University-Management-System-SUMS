using System;

namespace SmartAttendance.Core.Entities
{
    public class CourseWaitlist
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Waitlisted"; // "Waitlisted", "Enrolled", "Canceled"

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
        public virtual Course Course { get; set; } = null!;
    }
}
