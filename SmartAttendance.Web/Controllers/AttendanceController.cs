using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly IAttendanceService _attendanceService;

        public AttendanceController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        [HttpGet("attendance/scan/{token}")]
        public async Task<IActionResult> Scan(string token)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                // Redirect to login with return URL
                return RedirectToAction("Login", "Account", new { returnUrl = $"/attendance/scan/{token}" });
            }

            if (!User.IsInRole(UserRoles.Student))
            {
                TempData["ErrorMessage"] = "Only students are authorized to scan QR codes for attendance.";
                return RedirectToAction("Login", "Account");
            }

            int studentId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var result = await _attendanceService.ScanAttendanceAsync(studentId, token);

            return View(result);
        }
    }
}
