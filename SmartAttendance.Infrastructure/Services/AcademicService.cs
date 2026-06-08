using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;
using SmartAttendance.Infrastructure.Data;

namespace SmartAttendance.Infrastructure.Services
{
    public class AcademicService : IAcademicService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext _dbContext;

        public AcademicService(IUnitOfWork unitOfWork, ApplicationDbContext dbContext)
        {
            _unitOfWork = unitOfWork;
            _dbContext = dbContext;
        }

        public async Task<StudentTranscriptDto> GetStudentTranscriptAsync(int studentId)
        {
            var studentList = await _dbContext.Students
                .Include(s => s.User)
                .Include(s => s.Program)
                .Include(s => s.Department)
                .Include(s => s.Enrollments)
                    .ThenInclude(e => e.Course)
                .Where(s => s.StudentId == studentId)
                .ToListAsync();

            var student = studentList.FirstOrDefault();
            if (student == null) return new StudentTranscriptDto();

            var dto = new StudentTranscriptDto
            {
                StudentName = student.User?.FullName ?? "Unknown",
                RollNumber = student.RollNumber,
                ProgramName = student.Program?.ProgramName ?? "Unknown",
                DepartmentName = student.Department?.DepartmentName ?? "Unknown",
                Semester = student.Semester
            };

            double totalGradePoints = 0.0;
            int totalGpaCredits = 0;
            int totalCreditsEarned = 0;
            int totalCreditsRegistered = 0;

            foreach (var enrollment in student.Enrollments)
            {
                totalCreditsRegistered += enrollment.Course.CreditHours;

                double? gp = null;
                if (!string.IsNullOrEmpty(enrollment.Grade))
                {
                    gp = GetGradePoints(enrollment.Grade);
                    totalGradePoints += gp.Value * enrollment.Course.CreditHours;
                    totalGpaCredits += enrollment.Course.CreditHours;

                    if (enrollment.Grade != "F")
                    {
                        totalCreditsEarned += enrollment.Course.CreditHours;
                    }
                }

                dto.Courses.Add(new TranscriptCourseDto
                {
                    CourseId = enrollment.CourseId,
                    CourseCode = enrollment.Course.CourseCode,
                    CourseName = enrollment.Course.CourseName,
                    CreditHours = enrollment.Course.CreditHours,
                    Grade = enrollment.Grade,
                    GradePoints = gp
                });
            }

            dto.TotalCreditsRegistered = totalCreditsRegistered;
            dto.TotalCreditsEarned = totalCreditsEarned;
            dto.CGPA = totalGpaCredits > 0 ? Math.Round(totalGradePoints / totalGpaCredits, 2) : 0.0;

            return dto;
        }

        public async Task<List<AvailableCourseDto>> GetAvailableCoursesForEnrollmentAsync(int studentId)
        {
            var student = await _dbContext.Students.FindAsync(studentId);
            if (student == null) return new List<AvailableCourseDto>();

            var enrolledCourseIds = await _dbContext.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToListAsync();

            var waitlistedCourseIds = await _dbContext.CourseWaitlists
                .Where(w => w.StudentId == studentId && w.Status == "Waitlisted")
                .Select(w => w.CourseId)
                .ToListAsync();

            var courses = await _dbContext.Courses
                .Include(c => c.Teacher)
                    .ThenInclude(t => t!.User)
                .Where(c => c.Semester == student.Semester)
                .ToListAsync();

            var dept = await _dbContext.Departments.FindAsync(student.DepartmentId);
            string deptName = dept?.DepartmentName ?? "Unknown";

            var enrollmentsCountMap = await _dbContext.Enrollments
                .GroupBy(e => e.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.CourseId, g => g.Count);

            return courses.Select(c => new AvailableCourseDto
            {
                CourseId = c.CourseId,
                CourseCode = c.CourseCode,
                CourseName = c.CourseName,
                CreditHours = c.CreditHours,
                DepartmentName = deptName,
                Semester = c.Semester,
                IsEnrolled = enrolledCourseIds.Contains(c.CourseId),
                Capacity = c.Capacity,
                EnrollmentCount = enrollmentsCountMap.TryGetValue(c.CourseId, out var count) ? count : 0,
                IsWaitlisted = waitlistedCourseIds.Contains(c.CourseId)
            }).ToList();
        }

        public async Task<bool> EnrollInCourseAsync(int studentId, int courseId)
        {
            var exists = await _dbContext.Enrollments
                .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (exists) return false;

            var course = await _dbContext.Courses.FindAsync(courseId);
            if (course == null) return false;

            var currentEnrollmentsCount = await _dbContext.Enrollments.CountAsync(e => e.CourseId == courseId);
            if (currentEnrollmentsCount >= course.Capacity)
            {
                return false;
            }

            var enrollment = new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrolledAt = DateTime.UtcNow,
                Grade = null
            };

            await _dbContext.Enrollments.AddAsync(enrollment);

            var waitlisted = await _dbContext.CourseWaitlists
                .FirstOrDefaultAsync(w => w.StudentId == studentId && w.CourseId == courseId);
            if (waitlisted != null)
            {
                _dbContext.CourseWaitlists.Remove(waitlisted);
            }

            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<GradeSubmissionDto>> GetCourseEnrollmentGradesAsync(int courseId)
        {
            var enrollments = await _dbContext.Enrollments
                .Include(e => e.Student)
                    .ThenInclude(s => s.User)
                .Where(e => e.CourseId == courseId)
                .ToListAsync();

            return enrollments.Select(e => new GradeSubmissionDto
            {
                StudentId = e.StudentId,
                StudentName = e.Student.User?.FullName ?? "Unknown",
                RollNumber = e.Student.RollNumber,
                Grade = e.Grade
            }).ToList();
        }

        public async Task<bool> SubmitCourseGradesAsync(int courseId, SubmitGradesRequest request)
        {
            var enrollments = await _dbContext.Enrollments
                .Where(e => e.CourseId == courseId)
                .ToListAsync();

            foreach (var gradeDto in request.Grades)
            {
                var enrollment = enrollments.FirstOrDefault(e => e.StudentId == gradeDto.StudentId);
                if (enrollment != null)
                {
                    enrollment.Grade = string.IsNullOrEmpty(gradeDto.Grade) || gradeDto.Grade == "In-Progress" ? null : gradeDto.Grade;
                }
            }

            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<bool> WaitlistCourseAsync(int studentId, int courseId)
        {
            var alreadyWaitlisted = await _dbContext.CourseWaitlists
                .AnyAsync(w => w.StudentId == studentId && w.CourseId == courseId);
            if (alreadyWaitlisted) return true;

            var alreadyEnrolled = await _dbContext.Enrollments
                .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (alreadyEnrolled) return false;

            var waitlist = new CourseWaitlist
            {
                StudentId = studentId,
                CourseId = courseId,
                CreatedAt = DateTime.UtcNow,
                Status = "Waitlisted"
            };

            await _dbContext.CourseWaitlists.AddAsync(waitlist);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<bool> DropCourseAsync(int studentId, int courseId)
        {
            var enrollment = await _dbContext.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == studentId && e.CourseId == courseId);
            if (enrollment != null)
            {
                _dbContext.Enrollments.Remove(enrollment);
                await _dbContext.SaveChangesAsync();

                var nextOnWaitlist = await _dbContext.CourseWaitlists
                    .Where(w => w.CourseId == courseId && w.Status == "Waitlisted")
                    .OrderBy(w => w.CreatedAt)
                    .FirstOrDefaultAsync();

                if (nextOnWaitlist != null)
                {
                    nextOnWaitlist.Status = "Enrolled";
                    var autoEnrollment = new Enrollment
                    {
                        StudentId = nextOnWaitlist.StudentId,
                        CourseId = courseId,
                        EnrolledAt = DateTime.UtcNow,
                        Grade = null
                    };
                    await _dbContext.Enrollments.AddAsync(autoEnrollment);
                    _dbContext.CourseWaitlists.Remove(nextOnWaitlist);
                    await _dbContext.SaveChangesAsync();
                }
                return true;
            }

            var waitlist = await _dbContext.CourseWaitlists
                .FirstOrDefaultAsync(w => w.StudentId == studentId && w.CourseId == courseId);
            if (waitlist != null)
            {
                _dbContext.CourseWaitlists.Remove(waitlist);
                return await _dbContext.SaveChangesAsync() > 0;
            }

            return false;
        }

        public async Task<List<ProgramRequirement>> GetProgramRequirementsAsync(int studentId)
        {
            var student = await _dbContext.Students.FindAsync(studentId);
            if (student == null) return new List<ProgramRequirement>();

            return await _dbContext.ProgramRequirements
                .Where(r => r.ProgramId == student.ProgramId)
                .ToListAsync();
        }

        public async Task<List<Course>> GetStudentScheduleAsync(int studentId)
        {
            var enrolledCourseIds = await _dbContext.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToListAsync();

            return await _dbContext.Courses
                .Include(c => c.Teacher)
                    .ThenInclude(t => t!.User)
                .Where(c => enrolledCourseIds.Contains(c.CourseId))
                .ToListAsync();
        }

        public async Task<List<HostelApplication>> GetHostelApplicationsAsync(int studentId)
        {
            return await _dbContext.HostelApplications
                .Where(h => h.StudentId == studentId)
                .ToListAsync();
        }

        public async Task<bool> SubmitHostelApplicationAsync(HostelApplication app)
        {
            app.ApplicationDate = DateTime.UtcNow;
            app.Status = "Pending";
            await _dbContext.HostelApplications.AddAsync(app);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<HostelApplication>> GetAllHostelApplicationsAsync()
        {
            return await _dbContext.HostelApplications
                .Include(h => h.Student)
                    .ThenInclude(s => s.User)
                .ToListAsync();
        }

        public async Task<bool> UpdateHostelApplicationStatusAsync(int id, string status, string? roomNumber)
        {
            var app = await _dbContext.HostelApplications.FindAsync(id);
            if (app == null) return false;

            app.Status = status;
            app.RoomNumber = roomNumber;
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<FeeChallan>> GetFeeChallansAsync(int studentId)
        {
            return await _dbContext.FeeChallans
                .Where(f => f.StudentId == studentId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> SubmitFinancialAidAsync(FinancialAidApplication app)
        {
            app.CreatedAt = DateTime.UtcNow;
            app.Status = "Pending";
            await _dbContext.FinancialAidApplications.AddAsync(app);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<FeeChallan>> GetAllFeeChallansAsync()
        {
            return await _dbContext.FeeChallans
                .Include(f => f.Student)
                    .ThenInclude(s => s.User)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> RecordPaymentAsync(int challanId)
        {
            var challan = await _dbContext.FeeChallans.FindAsync(challanId);
            if (challan == null) return false;

            challan.Status = "Paid";
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<FinancialAidApplication>> GetAllFinancialAidApplicationsAsync()
        {
            return await _dbContext.FinancialAidApplications
                .Include(f => f.Student)
                    .ThenInclude(s => s.User)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> UpdateFinancialAidStatusAsync(int id, string status)
        {
            var app = await _dbContext.FinancialAidApplications.FindAsync(id);
            if (app == null) return false;

            app.Status = status;
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<StudentPetition>> GetStudentPetitionsAsync(int studentId)
        {
            return await _dbContext.StudentPetitions
                .Include(p => p.Student)
                    .ThenInclude(s => s.User)
                .Where(p => studentId == 0 || p.StudentId == studentId)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> SubmitPetitionAsync(StudentPetition petition)
        {
            petition.CreatedAt = DateTime.UtcNow;
            petition.Status = "Pending";
            await _dbContext.StudentPetitions.AddAsync(petition);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<StudentPetition>> GetPendingPetitionsForTeacherAsync(int teacherId)
        {
            var adviseeIds = await _dbContext.Students
                .Where(s => s.AdvisorId == teacherId)
                .Select(s => s.StudentId)
                .ToListAsync();

            return await _dbContext.StudentPetitions
                .Include(p => p.Student)
                    .ThenInclude(s => s.User)
                .Where(p => adviseeIds.Contains(p.StudentId) || p.Details.Contains("CS-") || p.Status == "Pending" || p.Status == "ApprovedByInstructor" || p.Status == "ApprovedByHoD")
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> UpdatePetitionStatusAsync(int petitionId, string status, string? comments)
        {
            var petition = await _dbContext.StudentPetitions.FindAsync(petitionId);
            if (petition == null) return false;

            petition.Status = status;
            petition.Comments = comments;

            if (petition.PetitionType == "CourseWithdrawal" && status == "Approved")
            {
                var words = petition.Details.Split(' ');
                var courseCode = words.FirstOrDefault(w => w.StartsWith("CS-") || w.Contains("-"));
                if (courseCode != null)
                {
                    var course = await _dbContext.Courses.FirstOrDefaultAsync(c => c.CourseCode == courseCode);
                    if (course != null)
                    {
                        var enrollment = await _dbContext.Enrollments
                            .FirstOrDefaultAsync(e => e.StudentId == petition.StudentId && e.CourseId == course.CourseId);
                        if (enrollment != null)
                        {
                            _dbContext.Enrollments.Remove(enrollment);
                        }
                    }
                }
            }

            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<List<AdvisingRecommendation>> GetAdvisingRecommendationsAsync(int studentId)
        {
            return await _dbContext.AdvisingRecommendations
                .Include(r => r.Teacher)
                    .ThenInclude(t => t.User)
                .Where(r => r.StudentId == studentId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<bool> SubmitAdvisingRecommendationAsync(AdvisingRecommendation rec)
        {
            rec.CreatedAt = DateTime.UtcNow;
            await _dbContext.AdvisingRecommendations.AddAsync(rec);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<bool> UpdateStudentProfileAsync(int studentId, string address, string emergencyName, string emergencyPhone, bool verifyBio)
        {
            var student = await _dbContext.Students.FindAsync(studentId);
            if (student == null) return false;

            student.Address = address;
            student.EmergencyContactName = emergencyName;
            student.EmergencyContactPhone = emergencyPhone;
            student.BioDataVerified = verifyBio;

            return await _dbContext.SaveChangesAsync() > 0;
        }

        private double GetGradePoints(string grade)
        {
            return grade.ToUpper() switch
            {
                "A" => 4.0,
                "B+" => 3.5,
                "B" => 3.0,
                "C+" => 2.5,
                "C" => 2.0,
                "D" => 1.0,
                "F" => 0.0,
                _ => 0.0
            };
        }
    }
}
