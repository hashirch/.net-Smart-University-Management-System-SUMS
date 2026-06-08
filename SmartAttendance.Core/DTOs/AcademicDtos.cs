using System.Collections.Generic;

namespace SmartAttendance.Core.DTOs
{
    public class GradeSubmissionDto
    {
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string RollNumber { get; set; } = string.Empty;
        public string? Grade { get; set; } // e.g. "A", "B", "C", "D", "F", or null
    }

    public class SubmitGradesRequest
    {
        public List<GradeSubmissionDto> Grades { get; set; } = new List<GradeSubmissionDto>();
    }

    public class TranscriptCourseDto
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public string? Grade { get; set; }
        public double? GradePoints { get; set; }
    }

    public class StudentTranscriptDto
    {
        public string StudentName { get; set; } = string.Empty;
        public string RollNumber { get; set; } = string.Empty;
        public string ProgramName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int Semester { get; set; }
        public double CGPA { get; set; }
        public int TotalCreditsRegistered { get; set; }
        public int TotalCreditsEarned { get; set; }
        public List<TranscriptCourseDto> Courses { get; set; } = new List<TranscriptCourseDto>();
    }

    public class AvailableCourseDto
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int CreditHours { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int Semester { get; set; }
        public bool IsEnrolled { get; set; }
        public int Capacity { get; set; }
        public int EnrollmentCount { get; set; }
        public bool IsWaitlisted { get; set; }
    }
}
