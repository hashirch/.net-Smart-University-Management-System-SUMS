using System;

namespace SmartAttendance.Core.Entities
{
    public class HostelApplication
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string HostelName { get; set; } = string.Empty;
        public string RoomType { get; set; } = "Double"; // Single, Double, Triple
        public string Preferences { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public string? RoomNumber { get; set; }
        public DateTime ApplicationDate { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
    }
}
