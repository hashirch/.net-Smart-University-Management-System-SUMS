using System;

namespace SmartAttendance.Core.DTOs
{
    public class StartSessionRequest
    {
        public int CourseId { get; set; }
        public int TeacherId { get; set; }
        public int DurationMinutes { get; set; } = 2; // Default 2 minutes
    }

    public class SessionDto
    {
        public int SessionId { get; set; }
        public int CourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int TeacherId { get; set; }
        public string TeacherName { get; set; } = string.Empty;
        public DateTime SessionDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string QRToken { get; set; } = string.Empty;
        public DateTime ExpiryTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Base64QrCode { get; set; }
    }

    public class ScanAttendanceRequest
    {
        public string QRToken { get; set; } = string.Empty;
    }

    public class ScanAttendanceResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string RollNumber { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public DateTime AttendanceDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class ManualAttendanceRequest
    {
        public int SessionId { get; set; }
        public int StudentId { get; set; }
        public string Status { get; set; } = "Present";
    }

    public class AttendanceRecordDto
    {
        public int AttendanceId { get; set; }
        public int StudentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string RollNumber { get; set; } = string.Empty;
        public int SessionId { get; set; }
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public DateTime AttendanceDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
