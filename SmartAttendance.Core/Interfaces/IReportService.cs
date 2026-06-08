using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;

namespace SmartAttendance.Core.Interfaces
{
    public interface IReportService
    {
        Task<byte[]> GenerateStudentAttendancePdfAsync(int studentId, ReportFilterDto filter);
        Task<byte[]> GenerateCourseAttendancePdfAsync(int courseId, ReportFilterDto filter);
        Task<byte[]> GenerateCourseAttendanceExcelAsync(int courseId, ReportFilterDto filter);
        Task<byte[]> GenerateUniversityAttendancePdfAsync(ReportFilterDto filter);
        Task<byte[]> GenerateUniversityAttendanceExcelAsync(ReportFilterDto filter);
    }
}
