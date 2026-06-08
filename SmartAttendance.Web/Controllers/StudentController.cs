using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Controllers
{
    [Authorize(Roles = UserRoles.Student)]
    public class StudentController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly IReportService _reportService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAcademicService _academicService;

        public StudentController(
            IAttendanceService attendanceService,
            IReportService reportService,
            IUnitOfWork unitOfWork,
            IAcademicService academicService)
        {
            _attendanceService = attendanceService;
            _reportService = reportService;
            _unitOfWork = unitOfWork;
            _academicService = academicService;
        }

        private int GetStudentId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        public async Task<IActionResult> Dashboard()
        {
            var stats = await _attendanceService.GetStudentDashboardStatsAsync(GetStudentId());
            return View(stats);
        }

        [HttpGet]
        public IActionResult ScanSimulator()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScanSimulator(string qrToken)
        {
            if (string.IsNullOrEmpty(qrToken))
            {
                ModelState.AddModelError("", "QR token cannot be empty.");
                return View();
            }

            var result = await _attendanceService.ScanAttendanceAsync(GetStudentId(), qrToken);
            if (result.Success)
            {
                TempData["SuccessMessage"] = $"Attendance marked present in {result.CourseName}!";
                return RedirectToAction(nameof(Dashboard));
            }

            ModelState.AddModelError("", result.Message);
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(int? courseId, DateTime? startDate, DateTime? endDate)
        {
            var filter = new ReportFilterDto { CourseId = courseId, StartDate = startDate, EndDate = endDate };
            var pdfBytes = await _reportService.GenerateStudentAttendancePdfAsync(GetStudentId(), filter);
            
            string fileName = $"MyAttendanceReport_{DateTime.UtcNow:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var studentList = await _unitOfWork.Students.FindAsync(s => s.StudentId == GetStudentId());
            var student = studentList.FirstOrDefault();
            if (student == null) return NotFound();

            // Load related entities using UnitOfWork
            var user = await _unitOfWork.Users.GetByIdAsync(student.StudentId);
            student.User = user!;
            
            var dept = await _unitOfWork.Departments.GetByIdAsync(student.DepartmentId);
            student.Department = dept!;

            var prog = await _unitOfWork.Programs.GetByIdAsync(student.ProgramId);
            student.Program = prog!;

            if (student.AdvisorId.HasValue)
            {
                var advisor = await _unitOfWork.Teachers.GetByIdAsync(student.AdvisorId.Value);
                if (advisor != null)
                {
                    advisor.User = (await _unitOfWork.Users.GetByIdAsync(advisor.TeacherId))!;
                    student.Advisor = advisor;
                }
            }

            return View(student);
        }

        [HttpGet]
        public async Task<IActionResult> Transcript()
        {
            var transcript = await _academicService.GetStudentTranscriptAsync(GetStudentId());
            return View(transcript);
        }

        [HttpGet]
        public async Task<IActionResult> RegisterCourses()
        {
            var courses = await _academicService.GetAvailableCoursesForEnrollmentAsync(GetStudentId());
            return View(courses);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int courseId)
        {
            var success = await _academicService.EnrollInCourseAsync(GetStudentId(), courseId);
            if (success)
            {
                TempData["SuccessMessage"] = "Successfully enrolled in the course!";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to enroll. Course might be at full capacity (use Waitlist), or you are already registered.";
            }
            return RedirectToAction(nameof(RegisterCourses));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Drop(int courseId)
        {
            var success = await _academicService.DropCourseAsync(GetStudentId(), courseId);
            if (success)
            {
                TempData["SuccessMessage"] = "Successfully dropped the course.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to drop the course.";
            }
            return RedirectToAction(nameof(RegisterCourses));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Waitlist(int courseId)
        {
            var success = await _academicService.WaitlistCourseAsync(GetStudentId(), courseId);
            if (success)
            {
                TempData["SuccessMessage"] = "Successfully added to the course waitlist.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to waitlist the course.";
            }
            return RedirectToAction(nameof(RegisterCourses));
        }

        [HttpGet]
        public async Task<IActionResult> DegreeProgress()
        {
            var studentId = GetStudentId();
            var transcript = await _academicService.GetStudentTranscriptAsync(studentId);
            var requirements = await _academicService.GetProgramRequirementsAsync(studentId);
            
            ViewBag.Transcript = transcript;
            ViewBag.Requirements = requirements;

            double requiredCredits = requirements.Count > 0 ? requirements.Where(r => r.IsRequired).Sum(r => r.CreditHours) : 130;
            if (requiredCredits == 0) requiredCredits = 130;
            double earnedCredits = transcript.TotalCreditsEarned;
            ViewBag.ProgressPercentage = Math.Min(100, Math.Round((earnedCredits / requiredCredits) * 100, 1));
            
            string standing = "Good Standing";
            if (transcript.CGPA < 1.70) standing = "Probation";
            else if (transcript.CGPA < 2.00) standing = "Academic Warning";
            ViewBag.AcademicStanding = standing;

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            var schedule = await _academicService.GetStudentScheduleAsync(GetStudentId());
            return View(schedule);
        }

        [HttpGet]
        public async Task<IActionResult> Hostel()
        {
            var apps = await _academicService.GetHostelApplicationsAsync(GetStudentId());
            return View(apps);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyHostel(string hostelName, string roomType, string preferences)
        {
            var app = new HostelApplication
            {
                StudentId = GetStudentId(),
                HostelName = hostelName,
                RoomType = roomType,
                Preferences = preferences
            };
            var success = await _academicService.SubmitHostelApplicationAsync(app);
            if (success)
            {
                TempData["SuccessMessage"] = "Hostel application submitted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to submit hostel application.";
            }
            return RedirectToAction(nameof(Hostel));
        }

        [HttpGet]
        public async Task<IActionResult> Finance()
        {
            var studentId = GetStudentId();
            var challans = await _academicService.GetFeeChallansAsync(studentId);
            return View(challans);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyFinancialAid(decimal incomeDetails, string reason, decimal requestedAmount)
        {
            var app = new FinancialAidApplication
            {
                StudentId = GetStudentId(),
                IncomeDetails = incomeDetails,
                Reason = reason,
                RequestedAmount = requestedAmount
            };
            var success = await _academicService.SubmitFinancialAidAsync(app);
            if (success)
            {
                TempData["SuccessMessage"] = "Financial aid application submitted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to submit financial aid application.";
            }
            return RedirectToAction(nameof(Finance));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayChallan(int id)
        {
            var success = await _academicService.RecordPaymentAsync(id);
            if (success)
            {
                TempData["SuccessMessage"] = "Payment recorded successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to process payment.";
            }
            return RedirectToAction(nameof(Finance));
        }

        [HttpGet]
        public async Task<IActionResult> Petitions()
        {
            var studentId = GetStudentId();
            var petitions = await _academicService.GetStudentPetitionsAsync(studentId);
            return View(petitions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitPetition(string petitionType, string details)
        {
            var petition = new StudentPetition
            {
                StudentId = GetStudentId(),
                PetitionType = petitionType,
                Details = details
            };
            var success = await _academicService.SubmitPetitionAsync(petition);
            if (success)
            {
                TempData["SuccessMessage"] = "Petition submitted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to submit petition.";
            }
            return RedirectToAction(nameof(Petitions));
        }

        [HttpGet]
        public async Task<IActionResult> UpdateProfile()
        {
            var studentList = await _unitOfWork.Students.FindAsync(s => s.StudentId == GetStudentId());
            var student = studentList.FirstOrDefault();
            if (student == null) return NotFound();

            var user = await _unitOfWork.Users.GetByIdAsync(student.StudentId);
            student.User = user!;

            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string address, string emergencyContactName, string emergencyContactPhone, bool verifyBio)
        {
            var success = await _academicService.UpdateStudentProfileAsync(GetStudentId(), address, emergencyContactName, emergencyContactPhone, verifyBio);
            if (success)
            {
                TempData["SuccessMessage"] = "Profile information updated and verified successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to update profile details.";
            }
            return RedirectToAction(nameof(Profile));
        }
    }
}
