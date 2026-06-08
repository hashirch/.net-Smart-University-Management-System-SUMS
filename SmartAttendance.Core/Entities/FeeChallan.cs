using System;

namespace SmartAttendance.Core.Entities
{
    public class FeeChallan
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int Semester { get; set; }
        public DateTime DueDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Unpaid"; // Paid, Unpaid
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
    }
}
