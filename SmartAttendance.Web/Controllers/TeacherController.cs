using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Controllers
{
    [Authorize(Roles = UserRoles.Teacher)]
    public class TeacherController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly IReportService _reportService;
        private readonly IQrCodeService _qrCodeService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAcademicService _academicService;

        public TeacherController(
            IAttendanceService attendanceService,
            IReportService reportService,
            IQrCodeService qrCodeService,
            IUnitOfWork unitOfWork,
            IAcademicService academicService)
        {
            _attendanceService = attendanceService;
            _reportService = reportService;
            _qrCodeService = qrCodeService;
            _unitOfWork = unitOfWork;
            _academicService = academicService;
        }

        private int GetTeacherId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        public async Task<IActionResult> Dashboard()
        {
            var stats = await _attendanceService.GetTeacherDashboardStatsAsync(GetTeacherId());
            return View(stats);
        }

        [HttpGet]
        public async Task<IActionResult> StartSession(int courseId)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.TeacherId != GetTeacherId()) return Unauthorized();

            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseId = courseId;
            return View(new StartSessionRequest { CourseId = courseId, TeacherId = GetTeacherId() });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartSession(StartSessionRequest request)
        {
            request.TeacherId = GetTeacherId();
            if (!ModelState.IsValid) return View(request);

            var session = await _attendanceService.StartSessionAsync(request);
            if (session == null)
            {
                ModelState.AddModelError("", "Unable to start session.");
                return View(request);
            }

            return RedirectToAction(nameof(ActiveSession), new { id = session.SessionId });
        }

        [HttpGet]
        public async Task<IActionResult> ActiveSession(int id)
        {
            var session = await _unitOfWork.AttendanceSessions.GetByIdAsync(id);
            if (session == null || session.TeacherId != GetTeacherId()) return NotFound();

            var course = await _unitOfWork.Courses.GetByIdAsync(session.CourseId);
            var users = await _unitOfWork.Users.FindAsync(u => u.Id == session.TeacherId);
            var teacherName = users.FirstOrDefault()?.FullName ?? "";

            var scanUrl = $"{Request.Scheme}://{Request.Host}/attendance/scan/{session.QRToken}";
            var qrBase64 = _qrCodeService.GenerateQrCodeBase64(scanUrl);

            var dto = new SessionDto
            {
                SessionId = session.SessionId,
                CourseId = session.CourseId,
                CourseCode = course?.CourseCode ?? "",
                CourseName = course?.CourseName ?? "",
                TeacherId = session.TeacherId,
                TeacherName = teacherName,
                SessionDate = session.SessionDate,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                QRToken = session.QRToken,
                ExpiryTime = session.ExpiryTime,
                Status = session.Status,
                Base64QrCode = qrBase64
            };

            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndSession(int id)
        {
            var success = await _attendanceService.EndSessionAsync(id);
            if (success)
            {
                TempData["SuccessMessage"] = "Session ended successfully.";
            }
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        public async Task<IActionResult> SessionAttendance(int id)
        {
            var session = await _unitOfWork.AttendanceSessions.GetByIdAsync(id);
            if (session == null || session.TeacherId != GetTeacherId()) return NotFound();

            var course = await _unitOfWork.Courses.GetByIdAsync(session.CourseId);
            ViewBag.CourseName = course?.CourseName ?? "";
            ViewBag.SessionId = id;

            var list = await _attendanceService.GetSessionAttendanceAsync(id);
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkManual(ManualAttendanceRequest request)
        {
            var success = await _attendanceService.MarkManualAttendanceAsync(request);
            if (success)
            {
                return Json(new { success = true, message = "Attendance updated successfully." });
            }
            return Json(new { success = false, message = "Failed to update attendance." });
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(int courseId, DateTime? startDate, DateTime? endDate)
        {
            var filter = new ReportFilterDto { StartDate = startDate, EndDate = endDate };
            var pdfBytes = await _reportService.GenerateCourseAttendancePdfAsync(courseId, filter);
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            
            string fileName = $"AttendanceReport_{course?.CourseCode ?? courseId.ToString()}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(int courseId, DateTime? startDate, DateTime? endDate)
        {
            var filter = new ReportFilterDto { StartDate = startDate, EndDate = endDate };
            var excelBytes = await _reportService.GenerateCourseAttendanceExcelAsync(courseId, filter);
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);

            string fileName = $"AttendanceReport_{course?.CourseCode ?? courseId.ToString()}.xlsx";
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ManageGrades(int courseId)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.TeacherId != GetTeacherId()) return Unauthorized();

            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseCode = course.CourseCode;
            ViewBag.CourseId = courseId;

            var grades = await _academicService.GetCourseEnrollmentGradesAsync(courseId);
            var model = new SubmitGradesRequest { Grades = grades };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageGrades(int courseId, SubmitGradesRequest model)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null || course.TeacherId != GetTeacherId()) return Unauthorized();

            var success = await _academicService.SubmitCourseGradesAsync(courseId, model);
            if (success)
            {
                TempData["SuccessMessage"] = "Grades submitted successfully.";
                return RedirectToAction(nameof(Dashboard));
            }

            ModelState.AddModelError("", "Failed to submit grades.");
            ViewBag.CourseName = course.CourseName;
            ViewBag.CourseCode = course.CourseCode;
            ViewBag.CourseId = courseId;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Advisees()
        {
            var teacherId = GetTeacherId();
            var advisees = await _unitOfWork.Students.FindAsync(s => s.AdvisorId == teacherId);
            
            foreach (var s in advisees)
            {
                s.User = (await _unitOfWork.Users.GetByIdAsync(s.StudentId))!;
                s.Program = (await _unitOfWork.Programs.GetByIdAsync(s.ProgramId))!;
            }

            return View(advisees);
        }

        [HttpGet]
        public async Task<IActionResult> AdviseeTranscript(int id)
        {
            var studentList = await _unitOfWork.Students.FindAsync(s => s.StudentId == id && s.AdvisorId == GetTeacherId());
            var student = studentList.FirstOrDefault();
            if (student == null) return Unauthorized();

            var transcript = await _academicService.GetStudentTranscriptAsync(id);
            ViewBag.StudentId = id;
            return View(transcript);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecommendCourses(int studentId, string recommendedCourses, string notes)
        {
            var rec = new AdvisingRecommendation
            {
                StudentId = studentId,
                TeacherId = GetTeacherId(),
                RecommendedCourses = recommendedCourses,
                Notes = notes
            };
            var success = await _academicService.SubmitAdvisingRecommendationAsync(rec);
            if (success)
            {
                TempData["SuccessMessage"] = "Course recommendation submitted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to submit course recommendation.";
            }
            return RedirectToAction(nameof(Advisees));
        }

        [HttpGet]
        public async Task<IActionResult> Petitions()
        {
            var list = await _academicService.GetPendingPetitionsForTeacherAsync(GetTeacherId());
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePetition(int id, string comments, string role)
        {
            string newStatus = "Approved";
            if (role == "Instructor") newStatus = "ApprovedByInstructor";
            else if (role == "HoD") newStatus = "ApprovedByHoD";
            
            var success = await _academicService.UpdatePetitionStatusAsync(id, newStatus, comments);
            if (success)
            {
                TempData["SuccessMessage"] = $"Petition status updated to: {newStatus}.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to update petition status.";
            }
            return RedirectToAction(nameof(Petitions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectPetition(int id, string comments)
        {
            var success = await _academicService.UpdatePetitionStatusAsync(id, "Rejected", comments);
            if (success)
            {
                TempData["SuccessMessage"] = "Petition rejected.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to reject petition.";
            }
            return RedirectToAction(nameof(Petitions));
        }
    }
}
