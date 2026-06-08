using System.Collections.Generic;

namespace SmartAttendance.Core.Entities
{
    public class Program
    {
        public int ProgramId { get; set; }
        public string ProgramName { get; set; } = string.Empty;
        public int Duration { get; set; } // e.g. 4 for 4-years BS, 2 for 2-years MS
        public int DepartmentId { get; set; }

        // Navigation properties
        public virtual Department Department { get; set; } = null!;
        public virtual ICollection<Student> Students { get; set; } = new List<Student>();
    }
}
