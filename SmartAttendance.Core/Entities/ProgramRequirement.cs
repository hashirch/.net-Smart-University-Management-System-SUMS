namespace SmartAttendance.Core.Entities
{
    public class ProgramRequirement
    {
        public int Id { get; set; }
        public int ProgramId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public bool IsRequired { get; set; } = true;

        // Navigation properties
        public virtual Program Program { get; set; } = null!;
    }
}
