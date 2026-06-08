using System;

namespace SmartAttendance.Core.Entities
{
    public class AdvisingRecommendation
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public int TeacherId { get; set; }
        public string RecommendedCourses { get; set; } = string.Empty; // Comma-separated course codes
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
        public virtual Teacher Teacher { get; set; } = null!;
    }
}
