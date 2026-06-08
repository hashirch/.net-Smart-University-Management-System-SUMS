using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Apis
{
    [ApiController]
    [Route("api/student")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = UserRoles.Student)]
    public class StudentApiController : ControllerBase
    {
        private readonly IAttendanceService _attendanceService;

        public StudentApiController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        private int GetStudentId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var stats = await _attendanceService.GetStudentDashboardStatsAsync(GetStudentId());
            return Ok(stats);
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetHistory([FromQuery] int? courseId, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
        {
            var filter = new ReportFilterDto { CourseId = courseId, StartDate = startDate, EndDate = endDate };
            var list = await _attendanceService.GetStudentAttendanceHistoryAsync(GetStudentId(), filter);
            return Ok(list);
        }
    }
}
