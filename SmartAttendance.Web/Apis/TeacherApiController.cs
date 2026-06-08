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
    [Route("api/teacher")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = UserRoles.Teacher)]
    public class TeacherApiController : ControllerBase
    {
        private readonly IAttendanceService _attendanceService;

        public TeacherApiController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        private int GetTeacherId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var stats = await _attendanceService.GetTeacherDashboardStatsAsync(GetTeacherId());
            return Ok(stats);
        }

        [HttpPost("session/start")]
        public async Task<IActionResult> StartSession([FromBody] StartSessionRequest request)
        {
            request.TeacherId = GetTeacherId();
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var session = await _attendanceService.StartSessionAsync(request);
            if (session == null) return BadRequest(new { message = "Failed to start session. Verify course mapping." });

            return Ok(session);
        }

        [HttpPost("session/end/{id}")]
        public async Task<IActionResult> EndSession(int id)
        {
            var result = await _attendanceService.EndSessionAsync(id);
            if (!result) return BadRequest(new { message = "Failed to end session or session not found." });

            return Ok(new { message = "Session ended successfully." });
        }

        [HttpPost("attendance/manual")]
        public async Task<IActionResult> MarkManual([FromBody] ManualAttendanceRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var result = await _attendanceService.MarkManualAttendanceAsync(request);
            if (!result) return BadRequest(new { message = "Failed to update attendance." });

            return Ok(new { message = "Attendance updated successfully." });
        }
    }
}
