using System;

namespace SmartAttendance.Core.Entities
{
    public class FinancialAidApplication
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public decimal IncomeDetails { get; set; }
        public string Reason { get; set; } = string.Empty;
        public decimal RequestedAmount { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual Student Student { get; set; } = null!;
    }
}
