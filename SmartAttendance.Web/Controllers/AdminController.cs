using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Web.Controllers
{
    [Authorize(Roles = UserRoles.Admin)]
    public class AdminController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAttendanceService _attendanceService;
        private readonly IEmailService _emailService;
        private readonly IAuthService _authService;
        private readonly IMapper _mapper;
        private readonly IAcademicService _academicService;

        public AdminController(
            IUnitOfWork unitOfWork,
            IAttendanceService attendanceService,
            IEmailService emailService,
            IAuthService authService,
            IMapper mapper,
            IAcademicService academicService)
        {
            _unitOfWork = unitOfWork;
            _attendanceService = attendanceService;
            _emailService = emailService;
            _authService = authService;
            _mapper = mapper;
            _academicService = academicService;
        }

        public async Task<IActionResult> Dashboard()
        {
            var stats = await _attendanceService.GetAdminDashboardStatsAsync();
            return View(stats);
        }

        #region Departments
        public async Task<IActionResult> Departments()
        {
            var depts = await _unitOfWork.Departments.GetAllAsync();
            return View(_mapper.Map<IEnumerable<DepartmentDto>>(depts));
        }

        [HttpGet]
        public IActionResult CreateDepartment() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDepartment(DepartmentDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var dept = _mapper.Map<Department>(model);
            await _unitOfWork.Departments.AddAsync(dept);
            await _unitOfWork.CompleteAsync();
            
            TempData["SuccessMessage"] = "Department created successfully.";
            return RedirectToAction(nameof(Departments));
        }

        [HttpGet]
        public async Task<IActionResult> EditDepartment(int id)
        {
            var dept = await _unitOfWork.Departments.GetByIdAsync(id);
            if (dept == null) return NotFound();
            return View(_mapper.Map<DepartmentDto>(dept));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDepartment(DepartmentDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var dept = await _unitOfWork.Departments.GetByIdAsync(model.DepartmentId);
            if (dept == null) return NotFound();

            dept.DepartmentName = model.DepartmentName;
            dept.DepartmentCode = model.DepartmentCode;
            dept.Description = model.Description;

            _unitOfWork.Departments.Update(dept);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Department updated successfully.";
            return RedirectToAction(nameof(Departments));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var dept = await _unitOfWork.Departments.GetByIdAsync(id);
            if (dept != null)
            {
                _unitOfWork.Departments.Delete(dept);
                await _unitOfWork.CompleteAsync();
                TempData["SuccessMessage"] = "Department deleted successfully.";
            }
            return RedirectToAction(nameof(Departments));
        }
        #endregion

        #region Programs
        public async Task<IActionResult> Programs()
        {
            var progs = await _unitOfWork.Programs.GetAllAsync();
            var depts = await _unitOfWork.Departments.GetAllAsync(); // For loading names
            return View(_mapper.Map<IEnumerable<ProgramDto>>(progs));
        }

        [HttpGet]
        public async Task<IActionResult> CreateProgram()
        {
            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProgram(ProgramDto model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                return View(model);
            }

            var prog = _mapper.Map<SmartAttendance.Core.Entities.Program>(model);
            await _unitOfWork.Programs.AddAsync(prog);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Program created successfully.";
            return RedirectToAction(nameof(Programs));
        }

        [HttpGet]
        public async Task<IActionResult> EditProgram(int id)
        {
            var prog = await _unitOfWork.Programs.GetByIdAsync(id);
            if (prog == null) return NotFound();

            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            return View(_mapper.Map<ProgramDto>(prog));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProgram(ProgramDto model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                return View(model);
            }

            var prog = await _unitOfWork.Programs.GetByIdAsync(model.ProgramId);
            if (prog == null) return NotFound();

            prog.ProgramName = model.ProgramName;
            prog.Duration = model.Duration;
            prog.DepartmentId = model.DepartmentId;

            _unitOfWork.Programs.Update(prog);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Program updated successfully.";
            return RedirectToAction(nameof(Programs));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProgram(int id)
        {
            var prog = await _unitOfWork.Programs.GetByIdAsync(id);
            if (prog != null)
            {
                _unitOfWork.Programs.Delete(prog);
                await _unitOfWork.CompleteAsync();
                TempData["SuccessMessage"] = "Program deleted successfully.";
            }
            return RedirectToAction(nameof(Programs));
        }
        #endregion

        #region Courses
        public async Task<IActionResult> Courses()
        {
            var courses = await _unitOfWork.Courses.GetAllAsync();
            var teachers = await _unitOfWork.Teachers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            
            var dtos = _mapper.Map<IEnumerable<CourseDto>>(courses);
            return View(dtos);
        }

        [HttpGet]
        public async Task<IActionResult> CreateCourse()
        {
            var teachers = await _unitOfWork.Teachers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            
            ViewBag.Teachers = teachers.Select(t => new {
                Id = t.TeacherId,
                Name = users.FirstOrDefault(u => u.Id == t.TeacherId)?.FullName ?? ""
            }).ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(CourseDto model)
        {
            if (!ModelState.IsValid)
            {
                var teachers = await _unitOfWork.Teachers.GetAllAsync();
                var users = await _unitOfWork.Users.GetAllAsync();
                ViewBag.Teachers = teachers.Select(t => new { Id = t.TeacherId, Name = users.FirstOrDefault(u => u.Id == t.TeacherId)?.FullName ?? "" }).ToList();
                return View(model);
            }

            var course = _mapper.Map<Course>(model);
            await _unitOfWork.Courses.AddAsync(course);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Course created successfully.";
            return RedirectToAction(nameof(Courses));
        }

        [HttpGet]
        public async Task<IActionResult> EditCourse(int id)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(id);
            if (course == null) return NotFound();

            var teachers = await _unitOfWork.Teachers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            ViewBag.Teachers = teachers.Select(t => new { Id = t.TeacherId, Name = users.FirstOrDefault(u => u.Id == t.TeacherId)?.FullName ?? "" }).ToList();

            return View(_mapper.Map<CourseDto>(course));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(CourseDto model)
        {
            if (!ModelState.IsValid)
            {
                var teachers = await _unitOfWork.Teachers.GetAllAsync();
                var users = await _unitOfWork.Users.GetAllAsync();
                ViewBag.Teachers = teachers.Select(t => new { Id = t.TeacherId, Name = users.FirstOrDefault(u => u.Id == t.TeacherId)?.FullName ?? "" }).ToList();
                return View(model);
            }

            var course = await _unitOfWork.Courses.GetByIdAsync(model.CourseId);
            if (course == null) return NotFound();

            course.CourseCode = model.CourseCode;
            course.CourseName = model.CourseName;
            course.CreditHours = model.CreditHours;
            course.TeacherId = model.TeacherId;
            course.Semester = model.Semester;

            _unitOfWork.Courses.Update(course);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Course updated successfully.";
            return RedirectToAction(nameof(Courses));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(id);
            if (course != null)
            {
                _unitOfWork.Courses.Delete(course);
                await _unitOfWork.CompleteAsync();
                TempData["SuccessMessage"] = "Course deleted successfully.";
            }
            return RedirectToAction(nameof(Courses));
        }

        [HttpGet]
        public async Task<IActionResult> AssignStudents(int id)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(id);
            if (course == null) return NotFound();

            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.CourseId == id);
            var enrolledStudentIds = enrollments.Select(e => e.StudentId).ToHashSet();

            var students = await _unitOfWork.Students.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();

            var list = new List<EnrollmentSelectionViewModel>();
            foreach (var student in students.Where(s => s.Semester == course.Semester))
            {
                var user = users.FirstOrDefault(u => u.Id == student.StudentId);
                list.Add(new EnrollmentSelectionViewModel
                {
                    StudentId = student.StudentId,
                    RollNumber = student.RollNumber,
                    FullName = user?.FullName ?? "",
                    IsEnrolled = enrolledStudentIds.Contains(student.StudentId)
                });
            }

            ViewBag.Course = course;
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignStudents(int courseId, List<int> studentIds)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) return NotFound();

            var existing = await _unitOfWork.Enrollments.FindAsync(e => e.CourseId == courseId);
            foreach (var ext in existing)
            {
                _unitOfWork.Enrollments.Delete(ext);
            }
            await _unitOfWork.CompleteAsync();

            if (studentIds != null)
            {
                foreach (var sId in studentIds)
                {
                    await _unitOfWork.Enrollments.AddAsync(new Enrollment
                    {
                        CourseId = courseId,
                        StudentId = sId
                    });
                }
                await _unitOfWork.CompleteAsync();
            }

            TempData["SuccessMessage"] = "Students assigned successfully.";
            return RedirectToAction(nameof(Courses));
        }
        #endregion

        #region Students
        public async Task<IActionResult> Students()
        {
            var students = await _unitOfWork.Students.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            var progs = await _unitOfWork.Programs.GetAllAsync();
            var depts = await _unitOfWork.Departments.GetAllAsync();

            var dtos = students.Select(s => {
                var u = users.FirstOrDefault(x => x.Id == s.StudentId);
                var p = progs.FirstOrDefault(x => x.ProgramId == s.ProgramId);
                var d = depts.FirstOrDefault(x => x.DepartmentId == s.DepartmentId);
                return new StudentDto
                {
                    StudentId = s.StudentId,
                    RollNumber = s.RollNumber,
                    FirstName = u?.FullName.Split(' ', 2)[0] ?? "",
                    LastName = u?.FullName.Contains(" ") == true ? u.FullName.Split(' ', 2)[1] : "",
                    Email = u?.Email ?? "",
                    Phone = u?.Phone ?? "",
                    Semester = s.Semester,
                    ProgramId = s.ProgramId,
                    ProgramName = p?.ProgramName ?? "",
                    DepartmentId = s.DepartmentId,
                    DepartmentName = d?.DepartmentName ?? "",
                    IsActive = u?.IsActive ?? false
                };
            }).ToList();

            return View(dtos);
        }

        [HttpGet]
        public async Task<IActionResult> CreateStudent()
        {
            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            ViewBag.Programs = await _unitOfWork.Programs.GetAllAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStudent(RegisterStudentRequest model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                ViewBag.Programs = await _unitOfWork.Programs.GetAllAsync();
                return View(model);
            }

            // Get Student Role
            var roles = await _unitOfWork.Roles.FindAsync(r => r.Name == UserRoles.Student);
            var studentRole = roles.FirstOrDefault();
            if (studentRole == null) return View(model);

            // Save via AuthService
            var success = await _authService.RegisterStudentAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Student registered successfully.";
                return RedirectToAction(nameof(Students));
            }

            ModelState.AddModelError(string.Empty, "Email or Roll Number already exists.");
            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            ViewBag.Programs = await _unitOfWork.Programs.GetAllAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditStudent(int id)
        {
            var student = await _unitOfWork.Students.GetByIdAsync(id);
            if (student == null) return NotFound();

            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return NotFound();

            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            ViewBag.Programs = await _unitOfWork.Programs.GetAllAsync();

            var model = new StudentDto
            {
                StudentId = student.StudentId,
                RollNumber = student.RollNumber,
                FirstName = user.FullName.Contains(" ") ? user.FullName.Split(' ', 2)[0] : user.FullName,
                LastName = user.FullName.Contains(" ") ? user.FullName.Split(' ', 2)[1] : "",
                Email = user.Email,
                Phone = user.Phone,
                Semester = student.Semester,
                ProgramId = student.ProgramId,
                DepartmentId = student.DepartmentId,
                IsActive = user.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStudent(StudentDto model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                ViewBag.Programs = await _unitOfWork.Programs.GetAllAsync();
                return View(model);
            }

            var student = await _unitOfWork.Students.GetByIdAsync(model.StudentId);
            var user = await _unitOfWork.Users.GetByIdAsync(model.StudentId);

            if (student == null || user == null) return NotFound();

            user.Email = model.Email;
            user.FullName = $"{model.FirstName} {model.LastName}";
            user.Phone = model.Phone;
            user.IsActive = model.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            student.RollNumber = model.RollNumber;
            student.Semester = model.Semester;
            student.ProgramId = model.ProgramId;
            student.DepartmentId = model.DepartmentId;

            _unitOfWork.Users.Update(user);
            _unitOfWork.Students.Update(student);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Student profile updated.";
            return RedirectToAction(nameof(Students));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStudent(int id)
        {
            // Cascade delete on student user deletes student records automatically
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user != null)
            {
                _unitOfWork.Users.Delete(user);
                await _unitOfWork.CompleteAsync();
                TempData["SuccessMessage"] = "Student deleted successfully.";
            }
            return RedirectToAction(nameof(Students));
        }
        #endregion

        #region Teachers
        public async Task<IActionResult> Teachers()
        {
            var teachers = await _unitOfWork.Teachers.GetAllAsync();
            var users = await _unitOfWork.Users.GetAllAsync();
            var depts = await _unitOfWork.Departments.GetAllAsync();

            var dtos = teachers.Select(t => {
                var u = users.FirstOrDefault(x => x.Id == t.TeacherId);
                var d = depts.FirstOrDefault(x => x.DepartmentId == t.DepartmentId);
                return new TeacherDto
                {
                    TeacherId = t.TeacherId,
                    Name = u?.FullName ?? "",
                    Email = u?.Email ?? "",
                    Phone = u?.Phone ?? "",
                    DepartmentId = t.DepartmentId,
                    DepartmentName = d?.DepartmentName ?? "",
                    IsActive = u?.IsActive ?? false
                };
            }).ToList();

            return View(dtos);
        }

        [HttpGet]
        public async Task<IActionResult> CreateTeacher()
        {
            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTeacher(RegisterTeacherRequest model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                return View(model);
            }

            var success = await _authService.RegisterTeacherAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Teacher registered successfully.";
                return RedirectToAction(nameof(Teachers));
            }

            ModelState.AddModelError(string.Empty, "Teacher email already exists.");
            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditTeacher(int id)
        {
            var teacher = await _unitOfWork.Teachers.GetByIdAsync(id);
            if (teacher == null) return NotFound();

            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user == null) return NotFound();

            ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();

            var model = new TeacherDto
            {
                TeacherId = teacher.TeacherId,
                Name = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                DepartmentId = teacher.DepartmentId,
                IsActive = user.IsActive
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTeacher(TeacherDto model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = await _unitOfWork.Departments.GetAllAsync();
                return View(model);
            }

            var teacher = await _unitOfWork.Teachers.GetByIdAsync(model.TeacherId);
            var user = await _unitOfWork.Users.GetByIdAsync(model.TeacherId);

            if (teacher == null || user == null) return NotFound();

            user.Email = model.Email;
            user.FullName = model.Name;
            user.Phone = model.Phone;
            user.IsActive = model.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            teacher.DepartmentId = model.DepartmentId;

            _unitOfWork.Users.Update(user);
            _unitOfWork.Teachers.Update(teacher);
            await _unitOfWork.CompleteAsync();

            TempData["SuccessMessage"] = "Teacher profile updated.";
            return RedirectToAction(nameof(Teachers));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTeacher(int id)
        {
            var user = await _unitOfWork.Users.GetByIdAsync(id);
            if (user != null)
            {
                _unitOfWork.Users.Delete(user);
                await _unitOfWork.CompleteAsync();
                TempData["SuccessMessage"] = "Teacher deleted successfully.";
            }
            return RedirectToAction(nameof(Teachers));
        }
        #endregion

        #region SMTP Settings
        [HttpGet]
        public async Task<IActionResult> SmtpSettings()
        {
            var settings = await _emailService.GetSmtpSettingsAsync();
            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SmtpSettings(SmtpSettings model)
        {
            if (!ModelState.IsValid) return View(model);

            await _emailService.SaveSmtpSettingsAsync(model);
            TempData["SuccessMessage"] = "SMTP configurations saved successfully.";
            return RedirectToAction(nameof(Dashboard));
        }
        #endregion

        #region University Management System Admin Actions
        [HttpGet]
        public async Task<IActionResult> HostelManagement()
        {
            var apps = await _academicService.GetAllHostelApplicationsAsync();
            return View(apps);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveHostel(int id, string roomNumber)
        {
            var success = await _academicService.UpdateHostelApplicationStatusAsync(id, "Approved", roomNumber);
            if (success)
            {
                TempData["SuccessMessage"] = "Hostel application approved and room allocated.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to approve hostel application.";
            }
            return RedirectToAction(nameof(HostelManagement));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectHostel(int id)
        {
            var success = await _academicService.UpdateHostelApplicationStatusAsync(id, "Rejected", null);
            if (success)
            {
                TempData["SuccessMessage"] = "Hostel application rejected.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to reject hostel application.";
            }
            return RedirectToAction(nameof(HostelManagement));
        }

        [HttpGet]
        public async Task<IActionResult> FinanceManagement()
        {
            var challans = await _academicService.GetAllFeeChallansAsync();
            var aidApps = await _academicService.GetAllFinancialAidApplicationsAsync();
            ViewBag.FinancialAidApplications = aidApps;
            return View(challans);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(int id)
        {
            var success = await _academicService.RecordPaymentAsync(id);
            if (success)
            {
                TempData["SuccessMessage"] = "Payment recorded successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to record payment.";
            }
            return RedirectToAction(nameof(FinanceManagement));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveFinancialAid(int id)
        {
            var success = await _academicService.UpdateFinancialAidStatusAsync(id, "Approved");
            if (success)
            {
                TempData["SuccessMessage"] = "Financial aid request approved.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to approve financial aid.";
            }
            return RedirectToAction(nameof(FinanceManagement));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectFinancialAid(int id)
        {
            var success = await _academicService.UpdateFinancialAidStatusAsync(id, "Rejected");
            if (success)
            {
                TempData["SuccessMessage"] = "Financial aid request rejected.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to reject financial aid.";
            }
            return RedirectToAction(nameof(FinanceManagement));
        }

        [HttpGet]
        public async Task<IActionResult> PetitionManagement()
        {
            var petitions = await _academicService.GetStudentPetitionsAsync(0);
            return View(petitions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApprovePetition(int id, string comments)
        {
            var success = await _academicService.UpdatePetitionStatusAsync(id, "Approved", comments);
            if (success)
            {
                TempData["SuccessMessage"] = "Petition approved.";
            }
            else
            {
                TempData["ErrorMessage"] = "Failed to approve petition.";
            }
            return RedirectToAction(nameof(PetitionManagement));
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
            return RedirectToAction(nameof(PetitionManagement));
        }
        #endregion
    }

    public class EnrollmentSelectionViewModel
    {
        public int StudentId { get; set; }
        public string RollNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsEnrolled { get; set; }
    }
}
