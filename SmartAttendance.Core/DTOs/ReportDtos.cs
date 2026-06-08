using System;
using System.Collections.Generic;

namespace SmartAttendance.Core.DTOs
{
    public class DashboardStatsDto
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalSessions { get; set; }
        public List<string> MonthlyLabels { get; set; } = new List<string>();
        public List<double> MonthlyValues { get; set; } = new List<double>();
        public List<string> CourseLabels { get; set; } = new List<string>();
        public List<double> CourseValues { get; set; } = new List<double>();
    }

    public class StudentLowAttendanceDto
    {
        public int StudentId { get; set; }
        public string RollNumber { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public int TotalClasses { get; set; }
        public int PresentClasses { get; set; }
        public double AttendancePercentage { get; set; }
    }

    public class TeacherDashboardDto
    {
        public List<CourseDto> AssignedCourses { get; set; } = new List<CourseDto>();
        public List<SessionDto> TodaySessions { get; set; } = new List<SessionDto>();
        public List<StudentLowAttendanceDto> LowAttendanceStudents { get; set; } = new List<StudentLowAttendanceDto>();
        public double OverallAttendanceRate { get; set; }
    }

    public class StudentDashboardDto
    {
        public int TotalClasses { get; set; }
        public int PresentClasses { get; set; }
        public int AbsentClasses { get; set; }
        public int LateClasses { get; set; }
        public double AttendancePercentage { get; set; }
        public List<CourseSummaryDto> CourseSummaries { get; set; } = new List<CourseSummaryDto>();
    }

    public class CourseSummaryDto
    {
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int TotalClasses { get; set; }
        public int PresentClasses { get; set; }
        public int AbsentClasses { get; set; }
        public int LateClasses { get; set; }
        public double AttendancePercentage { get; set; }
    }

    public class ReportFilterDto
    {
        public int? CourseId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? Semester { get; set; }
        public int? DepartmentId { get; set; }
        public int? ProgramId { get; set; }
    }
}
