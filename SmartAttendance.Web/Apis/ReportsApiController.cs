using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Apis
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class ReportsApiController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportsApiController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("student/{studentId}/pdf")]
        public async Task<IActionResult> GetStudentPdf(int studentId, [FromQuery] int? courseId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var filter = new ReportFilterDto { CourseId = courseId, StartDate = startDate, EndDate = endDate };
            var pdfBytes = await _reportService.GenerateStudentAttendancePdfAsync(studentId, filter);
            if (pdfBytes == null || pdfBytes.Length == 0) return NotFound(new { message = "Report not found or invalid student ID." });

            return File(pdfBytes, "application/pdf", $"Student_{studentId}_Report.pdf");
        }

        [HttpGet("course/{courseId}/pdf")]
        public async Task<IActionResult> GetCoursePdf(int courseId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var filter = new ReportFilterDto { StartDate = startDate, EndDate = endDate };
            var pdfBytes = await _reportService.GenerateCourseAttendancePdfAsync(courseId, filter);
            if (pdfBytes == null || pdfBytes.Length == 0) return NotFound(new { message = "Report not found." });

            return File(pdfBytes, "application/pdf", $"Course_{courseId}_Report.pdf");
        }

        [HttpGet("course/{courseId}/excel")]
        public async Task<IActionResult> GetCourseExcel(int courseId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var filter = new ReportFilterDto { StartDate = startDate, EndDate = endDate };
            var excelBytes = await _reportService.GenerateCourseAttendanceExcelAsync(courseId, filter);
            if (excelBytes == null || excelBytes.Length == 0) return NotFound(new { message = "Report not found." });

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Course_{courseId}_Report.xlsx");
        }
    }
}
