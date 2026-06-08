using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;

namespace SmartAttendance.Infrastructure.Services
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQrCodeService _qrCodeService;
        private readonly IEmailService _emailService;
        private readonly IServiceScopeFactory _scopeFactory;

        public AttendanceService(
            IUnitOfWork unitOfWork,
            IQrCodeService qrCodeService,
            IEmailService emailService,
            IServiceScopeFactory scopeFactory)
        {
            _unitOfWork = unitOfWork;
            _qrCodeService = qrCodeService;
            _emailService = emailService;
            _scopeFactory = scopeFactory;
        }

        public async Task<SessionDto?> StartSessionAsync(StartSessionRequest request)
        {
            var course = await _unitOfWork.Courses.GetByIdAsync(request.CourseId);
            if (course == null) return null;

            var teacherList = await _unitOfWork.Teachers.FindAsync(t => t.TeacherId == request.TeacherId);
            if (!teacherList.Any()) return null;

            var token = Guid.NewGuid().ToString("N");
            var now = DateTime.UtcNow;

            var session = new AttendanceSession
            {
                CourseId = request.CourseId,
                TeacherId = request.TeacherId,
                SessionDate = now.Date,
                StartTime = now.TimeOfDay,
                EndTime = now.AddMinutes(request.DurationMinutes).TimeOfDay,
                QRToken = token,
                ExpiryTime = now.AddMinutes(request.DurationMinutes),
                Status = SessionStatuses.Active
            };

            await _unitOfWork.AttendanceSessions.AddAsync(session);
            await _unitOfWork.CompleteAsync();

            // Fetch course details & teacher details for DTO mapping
            var teacherUserList = await _unitOfWork.Users.FindAsync(u => u.Id == request.TeacherId);
            var teacherUser = teacherUserList.FirstOrDefault();

            var scanUrl = $"https://localhost:5001/attendance/scan/{token}";
            var base64Qr = _qrCodeService.GenerateQrCodeBase64(scanUrl);

            return new SessionDto
            {
                SessionId = session.SessionId,
                CourseId = session.CourseId,
                CourseCode = course.CourseCode,
                CourseName = course.CourseName,
                TeacherId = session.TeacherId,
                TeacherName = teacherUser?.FullName ?? "Unknown",
                SessionDate = session.SessionDate,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                QRToken = session.QRToken,
                ExpiryTime = session.ExpiryTime,
                Status = session.Status,
                Base64QrCode = base64Qr
            };
        }

        public async Task<bool> EndSessionAsync(int sessionId)
        {
            var session = await _unitOfWork.AttendanceSessions.GetByIdAsync(sessionId);
            if (session == null) return false;

            session.Status = SessionStatuses.Ended;
            _unitOfWork.AttendanceSessions.Update(session);
            return await _unitOfWork.CompleteAsync() > 0;
        }

        public async Task<ScanAttendanceResponse> ScanAttendanceAsync(int studentId, string token)
        {
            var response = new ScanAttendanceResponse();

            var sessions = await _unitOfWork.AttendanceSessions.FindAsync(s => s.QRToken == token);
            var session = sessions.FirstOrDefault();

            if (session == null)
            {
                response.Success = false;
                response.Message = "Invalid QR code token.";
                return response;
            }

            // Check expiry
            if (session.Status == SessionStatuses.Expired || DateTime.UtcNow > session.ExpiryTime)
            {
                if (session.Status == SessionStatuses.Active)
                {
                    session.Status = SessionStatuses.Expired;
                    _unitOfWork.AttendanceSessions.Update(session);
                    await _unitOfWork.CompleteAsync();
                }
                response.Success = false;
                response.Message = "QR Code has expired.";
                return response;
            }

            if (session.Status == SessionStatuses.Ended)
            {
                response.Success = false;
                response.Message = "Attendance session has already ended.";
                return response;
            }

            // Verify enrollment
            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.StudentId == studentId && e.CourseId == session.CourseId);
            if (!enrollments.Any())
            {
                response.Success = false;
                response.Message = "You are not enrolled in this course.";
                return response;
            }

            // Check duplicate scan
            var existingRecords = await _unitOfWork.AttendanceRecords.FindAsync(r => r.StudentId == studentId && r.SessionId == session.SessionId);
            if (existingRecords.Any())
            {
                response.Success = false;
                response.Message = "Attendance already marked for this class.";
                return response;
            }

            // Mark Present
            var record = new AttendanceRecord
            {
                StudentId = studentId,
                SessionId = session.SessionId,
                AttendanceDate = DateTime.UtcNow,
                Status = AttendanceStatuses.Present
            };

            await _unitOfWork.AttendanceRecords.AddAsync(record);
            await _unitOfWork.CompleteAsync();

            // Get Details
            var students = await _unitOfWork.Students.FindAsync(s => s.StudentId == studentId);
            var student = students.FirstOrDefault();
            var users = await _unitOfWork.Users.FindAsync(u => u.Id == studentId);
            var user = users.FirstOrDefault();
            var course = await _unitOfWork.Courses.GetByIdAsync(session.CourseId);

            response.Success = true;
            response.Message = "Attendance marked successfully.";
            response.StudentName = user?.FullName ?? "";
            response.RollNumber = student?.RollNumber ?? "";
            response.CourseName = course?.CourseName ?? "";
            response.AttendanceDate = record.AttendanceDate;
            response.Status = record.Status;

            // Trigger background low-attendance check
            _ = Task.Run(async () =>
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var scopedAttendanceService = scope.ServiceProvider.GetRequiredService<IAttendanceService>();
                        await scopedAttendanceService.CheckAndSendLowAttendanceWarningsAsync(session.CourseId);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Async Warning Check Error: {ex.Message}");
                }
            });

            return response;
        }

        public async Task<bool> MarkManualAttendanceAsync(ManualAttendanceRequest request)
        {
            var session = await _unitOfWork.AttendanceSessions.GetByIdAsync(request.SessionId);
            if (session == null) return false;

            var existingList = await _unitOfWork.AttendanceRecords.FindAsync(r => r.StudentId == request.StudentId && r.SessionId == request.SessionId);
            var record = existingList.FirstOrDefault();

            if (record == null)
            {
                record = new AttendanceRecord
                {
                    StudentId = request.StudentId,
                    SessionId = request.SessionId,
                    AttendanceDate = DateTime.UtcNow,
                    Status = request.Status
                };
                await _unitOfWork.AttendanceRecords.AddAsync(record);
            }
            else
            {
                record.Status = request.Status;
                _unitOfWork.AttendanceRecords.Update(record);
            }

            var success = await _unitOfWork.CompleteAsync() > 0;

            if (success)
            {
                // Trigger background low-attendance check
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using (var scope = _scopeFactory.CreateScope())
                        {
                            var scopedAttendanceService = scope.ServiceProvider.GetRequiredService<IAttendanceService>();
                            await scopedAttendanceService.CheckAndSendLowAttendanceWarningsAsync(session.CourseId);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Async Warning Check Error: {ex.Message}");
                    }
                });
            }

            return success;
        }

        public async Task<IEnumerable<AttendanceRecordDto>> GetSessionAttendanceAsync(int sessionId)
        {
            var records = await _unitOfWork.AttendanceRecords.FindAsync(r => r.SessionId == sessionId);
            var users = await _unitOfWork.Users.GetAllAsync();
            var students = await _unitOfWork.Students.GetAllAsync();
            var session = await _unitOfWork.AttendanceSessions.GetByIdAsync(sessionId);
            var courseName = "";
            if (session != null)
            {
                var course = await _unitOfWork.Courses.GetByIdAsync(session.CourseId);
                courseName = course?.CourseName ?? "";
            }

            var result = new List<AttendanceRecordDto>();
            foreach (var r in records)
            {
                var studentObj = students.FirstOrDefault(s => s.StudentId == r.StudentId);
                var userObj = users.FirstOrDefault(u => u.Id == r.StudentId);

                result.Add(new AttendanceRecordDto
                {
                    AttendanceId = r.AttendanceId,
                    StudentId = r.StudentId,
                    StudentName = userObj?.FullName ?? "Unknown",
                    RollNumber = studentObj?.RollNumber ?? "",
                    SessionId = r.SessionId,
                    CourseId = session?.CourseId ?? 0,
                    CourseName = courseName,
                    AttendanceDate = r.AttendanceDate,
                    Status = r.Status
                });
            }

            return result;
        }

        public async Task<IEnumerable<AttendanceRecordDto>> GetStudentAttendanceHistoryAsync(int studentId, ReportFilterDto filter)
        {
            var records = await _unitOfWork.AttendanceRecords.FindAsync(r => r.StudentId == studentId);
            var courses = await _unitOfWork.Courses.GetAllAsync();
            var sessions = await _unitOfWork.AttendanceSessions.GetAllAsync();
            var users = await _unitOfWork.Users.FindAsync(u => u.Id == studentId);
            var user = users.FirstOrDefault();
            var students = await _unitOfWork.Students.FindAsync(s => s.StudentId == studentId);
            var studentObj = students.FirstOrDefault();

            if (filter.CourseId.HasValue)
            {
                records = records.Where(r => {
                    var s = sessions.FirstOrDefault(x => x.SessionId == r.SessionId);
                    return s != null && s.CourseId == filter.CourseId.Value;
                });
            }
            if (filter.StartDate.HasValue)
            {
                records = records.Where(r => r.AttendanceDate >= filter.StartDate.Value);
            }
            if (filter.EndDate.HasValue)
            {
                records = records.Where(r => r.AttendanceDate <= filter.EndDate.Value);
            }

            var result = new List<AttendanceRecordDto>();
            foreach (var r in records.OrderByDescending(r => r.AttendanceDate))
            {
                var sessionObj = sessions.FirstOrDefault(s => s.SessionId == r.SessionId);
                var courseObj = sessionObj != null ? courses.FirstOrDefault(c => c.CourseId == sessionObj.CourseId) : null;

                result.Add(new AttendanceRecordDto
                {
                    AttendanceId = r.AttendanceId,
                    StudentId = r.StudentId,
                    StudentName = user?.FullName ?? "",
                    RollNumber = studentObj?.RollNumber ?? "",
                    SessionId = r.SessionId,
                    CourseId = courseObj?.CourseId ?? 0,
                    CourseName = courseObj?.CourseName ?? "Unknown",
                    AttendanceDate = r.AttendanceDate,
                    Status = r.Status
                });
            }

            return result;
        }

        public async Task<DashboardStatsDto> GetAdminDashboardStatsAsync()
        {
            var students = await _unitOfWork.Students.GetAllAsync();
            var teachers = await _unitOfWork.Teachers.GetAllAsync();
            var courses = await _unitOfWork.Courses.GetAllAsync();
            var sessions = await _unitOfWork.AttendanceSessions.GetAllAsync();
            var records = await _unitOfWork.AttendanceRecords.GetAllAsync();

            var stats = new DashboardStatsDto
            {
                TotalStudents = students.Count(),
                TotalTeachers = teachers.Count(),
                TotalCourses = courses.Count(),
                TotalSessions = sessions.Count()
            };

            // Calculate monthly stats for the last 6 months
            var now = DateTime.UtcNow;
            for (int i = 5; i >= 0; i--)
            {
                var monthDate = now.AddMonths(-i);
                string monthLabel = monthDate.ToString("MMMM yyyy");
                stats.MonthlyLabels.Add(monthLabel);

                var monthRecords = records.Where(r => r.AttendanceDate.Month == monthDate.Month && r.AttendanceDate.Year == monthDate.Year).ToList();
                int total = monthRecords.Count;
                int present = monthRecords.Count(r => r.Status == AttendanceStatuses.Present || r.Status == AttendanceStatuses.Late);
                
                double rate = total == 0 ? 100.0 : ((double)present / total) * 100.0;
                stats.MonthlyValues.Add(Math.Round(rate, 1));
            }

            // Calculate Course averages (top 5 courses)
            foreach (var c in courses.Take(5))
            {
                var cSessions = sessions.Where(s => s.CourseId == c.CourseId).Select(s => s.SessionId).ToList();
                var cRecords = records.Where(r => cSessions.Contains(r.SessionId)).ToList();
                int total = cRecords.Count;
                int present = cRecords.Count(r => r.Status == AttendanceStatuses.Present || r.Status == AttendanceStatuses.Late);
                
                double rate = total == 0 ? 0.0 : ((double)present / total) * 100.0;
                stats.CourseLabels.Add(c.CourseCode);
                stats.CourseValues.Add(Math.Round(rate, 1));
            }

            return stats;
        }

        public async Task<TeacherDashboardDto> GetTeacherDashboardStatsAsync(int teacherId)
        {
            var courses = await _unitOfWork.Courses.FindAsync(c => c.TeacherId == teacherId);
            var sessions = await _unitOfWork.AttendanceSessions.FindAsync(s => s.TeacherId == teacherId);
            var today = DateTime.UtcNow.Date;
            var todaySessions = sessions.Where(s => s.SessionDate.Date == today).ToList();

            var stats = new TeacherDashboardDto();
            
            // Map Courses
            var courseList = courses.ToList();
            var allUsers = await _unitOfWork.Users.GetAllAsync();
            var teacherUser = allUsers.FirstOrDefault(u => u.Id == teacherId);
            string teacherName = teacherUser?.FullName ?? "";

            foreach (var c in courseList)
            {
                stats.AssignedCourses.Add(new CourseDto
                {
                    CourseId = c.CourseId,
                    CourseCode = c.CourseCode,
                    CourseName = c.CourseName,
                    CreditHours = c.CreditHours,
                    TeacherId = c.TeacherId,
                    TeacherName = teacherName,
                    Semester = c.Semester
                });
            }

            // Map Today Sessions
            foreach (var s in todaySessions)
            {
                var courseObj = courseList.FirstOrDefault(c => c.CourseId == s.CourseId);
                stats.TodaySessions.Add(new SessionDto
                {
                    SessionId = s.SessionId,
                    CourseId = s.CourseId,
                    CourseCode = courseObj?.CourseCode ?? "",
                    CourseName = courseObj?.CourseName ?? "",
                    TeacherId = s.TeacherId,
                    TeacherName = teacherName,
                    SessionDate = s.SessionDate,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    QRToken = s.QRToken,
                    ExpiryTime = s.ExpiryTime,
                    Status = s.Status
                });
            }

            // Fetch low attendance students for their courses
            var allEnrollments = await _unitOfWork.Enrollments.GetAllAsync();
            var allStudents = await _unitOfWork.Students.GetAllAsync();
            var allRecords = await _unitOfWork.AttendanceRecords.GetAllAsync();

            var teacherCourseIds = courseList.Select(c => c.CourseId).ToList();

            double overallTotal = 0;
            double overallPresent = 0;

            foreach (var cId in teacherCourseIds)
            {
                var courseObj = courseList.First(c => c.CourseId == cId);
                var cSessions = sessions.Where(s => s.CourseId == cId).ToList();
                var cSessionIds = cSessions.Select(s => s.SessionId).ToList();

                var cEnrollments = allEnrollments.Where(e => e.CourseId == cId).ToList();
                foreach (var enroll in cEnrollments)
                {
                    var studentObj = allStudents.FirstOrDefault(s => s.StudentId == enroll.StudentId);
                    if (studentObj == null) continue;

                    var studentUser = allUsers.FirstOrDefault(u => u.Id == enroll.StudentId);
                    
                    var studentRecords = allRecords.Where(r => r.StudentId == enroll.StudentId && cSessionIds.Contains(r.SessionId)).ToList();
                    int totalClasses = cSessions.Count;
                    int presentClasses = studentRecords.Count(r => r.Status == AttendanceStatuses.Present || r.Status == AttendanceStatuses.Late);
                    
                    overallTotal += totalClasses;
                    overallPresent += presentClasses;

                    double rate = totalClasses == 0 ? 100.0 : ((double)presentClasses / totalClasses) * 100.0;
                    if (rate < 75.0 && totalClasses > 0)
                    {
                        stats.LowAttendanceStudents.Add(new StudentLowAttendanceDto
                        {
                            StudentId = enroll.StudentId,
                            RollNumber = studentObj.RollNumber,
                            StudentName = studentUser?.FullName ?? "Unknown",
                            CourseId = cId,
                            CourseName = courseObj.CourseName,
                            TotalClasses = totalClasses,
                            PresentClasses = presentClasses,
                            AttendancePercentage = Math.Round(rate, 1)
                        });
                    }
                }
            }

            stats.OverallAttendanceRate = overallTotal == 0 ? 100.0 : Math.Round((overallPresent / overallTotal) * 100.0, 1);

            return stats;
        }

        public async Task<StudentDashboardDto> GetStudentDashboardStatsAsync(int studentId)
        {
            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.StudentId == studentId);
            var courseIds = enrollments.Select(e => e.CourseId).ToList();

            var allSessions = await _unitOfWork.AttendanceSessions.GetAllAsync();
            var allRecords = await _unitOfWork.AttendanceRecords.FindAsync(r => r.StudentId == studentId);
            var allCourses = await _unitOfWork.Courses.GetAllAsync();

            var stats = new StudentDashboardDto();

            int totalClassesAcc = 0;
            int presentClassesAcc = 0;
            int absentClassesAcc = 0;
            int lateClassesAcc = 0;

            foreach (var cId in courseIds)
            {
                var courseObj = allCourses.FirstOrDefault(c => c.CourseId == cId);
                if (courseObj == null) continue;

                var cSessions = allSessions.Where(s => s.CourseId == cId).ToList();
                var cSessionIds = cSessions.Select(s => s.SessionId).ToList();

                var studentRecords = allRecords.Where(r => cSessionIds.Contains(r.SessionId)).ToList();

                int total = cSessions.Count;
                int present = studentRecords.Count(r => r.Status == AttendanceStatuses.Present);
                int late = studentRecords.Count(r => r.Status == AttendanceStatuses.Late);
                int absent = total - (present + late); // Assumes absent unless present/late, or checks explicitly

                double percentage = total == 0 ? 100.0 : ((double)(present + late) / total) * 100.0;

                stats.CourseSummaries.Add(new CourseSummaryDto
                {
                    CourseId = cId,
                    CourseCode = courseObj.CourseCode,
                    CourseName = courseObj.CourseName,
                    TotalClasses = total,
                    PresentClasses = present,
                    AbsentClasses = absent,
                    LateClasses = late,
                    AttendancePercentage = Math.Round(percentage, 1)
                });

                totalClassesAcc += total;
                presentClassesAcc += present;
                lateClassesAcc += late;
                absentClassesAcc += absent;
            }

            stats.TotalClasses = totalClassesAcc;
            stats.PresentClasses = presentClassesAcc;
            stats.AbsentClasses = absentClassesAcc;
            stats.LateClasses = lateClassesAcc;
            stats.AttendancePercentage = totalClassesAcc == 0 ? 100.0 : Math.Round(((double)(presentClassesAcc + lateClassesAcc) / totalClassesAcc) * 100.0, 1);

            return stats;
        }

        public async Task CheckAndSendLowAttendanceWarningsAsync(int courseId)
        {
            var enrollments = await _unitOfWork.Enrollments.FindAsync(e => e.CourseId == courseId);
            var studentIds = enrollments.Select(e => e.StudentId).ToList();

            var sessions = await _unitOfWork.AttendanceSessions.FindAsync(s => s.CourseId == courseId);
            var sessionList = sessions.ToList();
            int totalSessions = sessionList.Count;

            if (totalSessions < 3) return; // Wait until at least 3 classes are held to avoid alerting too early!

            var course = await _unitOfWork.Courses.GetByIdAsync(courseId);
            if (course == null) return;

            var allRecords = await _unitOfWork.AttendanceRecords.GetAllAsync();
            var allUsers = await _unitOfWork.Users.GetAllAsync();
            var emailLogs = await _unitOfWork.EmailLogs.GetAllAsync();

            foreach (var studentId in studentIds)
            {
                var studentRecords = allRecords.Where(r => r.StudentId == studentId && sessionList.Select(s => s.SessionId).Contains(r.SessionId)).ToList();
                int attended = studentRecords.Count(r => r.Status == AttendanceStatuses.Present || r.Status == AttendanceStatuses.Late);
                
                double rate = ((double)attended / totalSessions) * 100.0;

                if (rate < 75.0)
                {
                    var user = allUsers.FirstOrDefault(u => u.Id == studentId);
                    if (user == null || string.IsNullOrEmpty(user.Email)) continue;

                    // Prevent spamming: Check if warning email was sent for this course to this student in the last 7 days
                    var warningSubject = "Attendance Warning Notification";
                    var recentWarnings = emailLogs.Where(l => 
                        l.RecipientEmail == user.Email && 
                        l.Subject == warningSubject && 
                        l.Body.Contains(course.CourseName) && 
                        l.SentDate > DateTime.UtcNow.AddDays(-7)
                    ).ToList();

                    if (!recentWarnings.Any())
                    {
                        await _emailService.SendAttendanceWarningAsync(user.Email, user.FullName, course.CourseName, rate);
                    }
                }
            }
        }
    }
}
