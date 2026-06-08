using System.Collections.Generic;
using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Core.Interfaces
{
    public interface IAttendanceService
    {
        Task<SessionDto?> StartSessionAsync(StartSessionRequest request);
        Task<bool> EndSessionAsync(int sessionId);
        Task<ScanAttendanceResponse> ScanAttendanceAsync(int studentId, string token);
        Task<bool> MarkManualAttendanceAsync(ManualAttendanceRequest request);
        Task<IEnumerable<AttendanceRecordDto>> GetSessionAttendanceAsync(int sessionId);
        Task<IEnumerable<AttendanceRecordDto>> GetStudentAttendanceHistoryAsync(int studentId, ReportFilterDto filter);
        Task<DashboardStatsDto> GetAdminDashboardStatsAsync();
        Task<TeacherDashboardDto> GetTeacherDashboardStatsAsync(int teacherId);
        Task<StudentDashboardDto> GetStudentDashboardStatsAsync(int studentId);
        Task CheckAndSendLowAttendanceWarningsAsync(int courseId);
    }
}
