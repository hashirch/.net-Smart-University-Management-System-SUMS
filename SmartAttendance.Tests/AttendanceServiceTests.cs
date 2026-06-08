using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Core.Interfaces;
using SmartAttendance.Infrastructure.Data;
using SmartAttendance.Infrastructure.Repositories;
using SmartAttendance.Infrastructure.Services;
using Xunit;
using ProgramEntity = SmartAttendance.Core.Entities.Program;

namespace SmartAttendance.Tests
{
    public class AttendanceServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly Mock<IQrCodeService> _qrCodeServiceMock;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly IAttendanceService _attendanceService;

        public AttendanceServiceTests()
        {
            // Set up clean InMemory Database for each test run
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _unitOfWork = new UnitOfWork(_context);
            _qrCodeServiceMock = new Mock<IQrCodeService>();
            _emailServiceMock = new Mock<IEmailService>();

            var scopeFactoryMock = new Mock<Microsoft.Extensions.DependencyInjection.IServiceScopeFactory>();
            var scopeMock = new Mock<Microsoft.Extensions.DependencyInjection.IServiceScope>();
            var serviceProviderMock = new Mock<IServiceProvider>();

            scopeFactoryMock.Setup(s => s.CreateScope()).Returns(scopeMock.Object);
            scopeMock.Setup(s => s.ServiceProvider).Returns(serviceProviderMock.Object);
            
            _attendanceService = new AttendanceService(_unitOfWork, _qrCodeServiceMock.Object, _emailServiceMock.Object, scopeFactoryMock.Object);

            serviceProviderMock.Setup(s => s.GetService(typeof(IAttendanceService))).Returns(_attendanceService);

            SeedDatabase();
        }

        private void SeedDatabase()
        {
            // Seed Roles
            _context.Roles.AddRange(new[]
            {
                new Role { Id = 1, Name = UserRoles.Admin },
                new Role { Id = 2, Name = UserRoles.Teacher },
                new Role { Id = 3, Name = UserRoles.Student }
            });

            // Seed Department and Program
            var dept = new Department { DepartmentId = 1, DepartmentCode = "CS", DepartmentName = "Computer Science" };
            _context.Departments.Add(dept);

            var prog = new ProgramEntity { ProgramId = 1, ProgramName = "BSCS", Duration = 4, DepartmentId = 1 };
            _context.Programs.Add(prog);

            // Seed Users & Student
            var user = new User { Id = 10, Email = "student@test.com", FullName = "John Doe", RoleId = 3, IsActive = true };
            _context.Users.Add(user);

            var student = new Student { StudentId = 10, RollNumber = "CS-2023-01", ProgramId = 1, DepartmentId = 1 };
            _context.Students.Add(student);

            // Seed Course
            var course = new Course { CourseId = 5, CourseCode = "CS-201", CourseName = "OOP", CreditHours = 4, Semester = 4 };
            _context.Courses.Add(course);

            // Seed Enrollment
            _context.Enrollments.Add(new Enrollment { StudentId = 10, CourseId = 5 });

            _context.SaveChanges();
        }

        [Fact]
        public async Task ScanAttendance_WithValidToken_ShouldMarkPresent()
        {
            // Arrange
            var token = "VALID_TOKEN";
            var session = new AttendanceSession
            {
                SessionId = 1,
                CourseId = 5,
                TeacherId = 100, // mock teacher
                QRToken = token,
                SessionDate = DateTime.UtcNow.Date,
                StartTime = DateTime.UtcNow.TimeOfDay,
                EndTime = DateTime.UtcNow.AddMinutes(5).TimeOfDay,
                ExpiryTime = DateTime.UtcNow.AddMinutes(5),
                Status = SessionStatuses.Active
            };
            _context.AttendanceSessions.Add(session);
            _context.SaveChanges();

            // Act
            var response = await _attendanceService.ScanAttendanceAsync(10, token);

            // Assert
            Assert.True(response.Success);
            Assert.Equal("Present", response.Status);
            Assert.Equal("OOP", response.CourseName);
            Assert.Equal("John Doe", response.StudentName);
            
            var records = _context.AttendanceRecords.Where(r => r.StudentId == 10 && r.SessionId == 1).ToList();
            Assert.Single(records);
            Assert.Equal("Present", records[0].Status);
        }

        [Fact]
        public async Task ScanAttendance_WithExpiredToken_ShouldFail()
        {
            // Arrange
            var token = "EXPIRED_TOKEN";
            var session = new AttendanceSession
            {
                SessionId = 2,
                CourseId = 5,
                TeacherId = 100,
                QRToken = token,
                SessionDate = DateTime.UtcNow.Date,
                StartTime = DateTime.UtcNow.AddMinutes(-10).TimeOfDay,
                EndTime = DateTime.UtcNow.AddMinutes(-8).TimeOfDay,
                ExpiryTime = DateTime.UtcNow.AddMinutes(-8), // Expired 8 minutes ago
                Status = SessionStatuses.Active
            };
            _context.AttendanceSessions.Add(session);
            _context.SaveChanges();

            // Act
            var response = await _attendanceService.ScanAttendanceAsync(10, token);

            // Assert
            Assert.False(response.Success);
            Assert.Contains("expired", response.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task ScanAttendance_WithDuplicateScan_ShouldPreventDoubleMarking()
        {
            // Arrange
            var token = "DUP_TOKEN";
            var session = new AttendanceSession
            {
                SessionId = 3,
                CourseId = 5,
                TeacherId = 100,
                QRToken = token,
                SessionDate = DateTime.UtcNow.Date,
                StartTime = DateTime.UtcNow.TimeOfDay,
                EndTime = DateTime.UtcNow.AddMinutes(5).TimeOfDay,
                ExpiryTime = DateTime.UtcNow.AddMinutes(5),
                Status = SessionStatuses.Active
            };
            _context.AttendanceSessions.Add(session);

            // Existing present record
            var record = new AttendanceRecord
            {
                StudentId = 10,
                SessionId = 3,
                Status = AttendanceStatuses.Present
            };
            _context.AttendanceRecords.Add(record);
            _context.SaveChanges();

            // Act
            var response = await _attendanceService.ScanAttendanceAsync(10, token);

            // Assert
            Assert.False(response.Success);
            Assert.Contains("already marked", response.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task ScanAttendance_WithNonEnrolledStudent_ShouldFail()
        {
            // Arrange
            var token = "TOKEN";
            var session = new AttendanceSession
            {
                SessionId = 4,
                CourseId = 5,
                TeacherId = 100,
                QRToken = token,
                SessionDate = DateTime.UtcNow.Date,
                StartTime = DateTime.UtcNow.TimeOfDay,
                EndTime = DateTime.UtcNow.AddMinutes(5).TimeOfDay,
                ExpiryTime = DateTime.UtcNow.AddMinutes(5),
                Status = SessionStatuses.Active
            };
            _context.AttendanceSessions.Add(session);

            // Register another student not enrolled in Course 5
            var user2 = new User { Id = 11, Email = "student2@test.com", FullName = "Jane Doe", RoleId = 3 };
            _context.Users.Add(user2);
            var student2 = new Student { StudentId = 11, RollNumber = "CS-2023-02", ProgramId = 1, DepartmentId = 1 };
            _context.Students.Add(student2);
            _context.SaveChanges();

            // Act
            var response = await _attendanceService.ScanAttendanceAsync(11, token);

            // Assert
            Assert.False(response.Success);
            Assert.Contains("not enrolled", response.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task CheckAndSendLowAttendanceWarnings_ShouldSendEmail_WhenBelow75Percent()
        {
            // Arrange
            // Seed 4 sessions
            var sessions = new List<AttendanceSession>();
            for (int i = 1; i <= 4; i++)
            {
                sessions.Add(new AttendanceSession
                {
                    SessionId = 10 + i,
                    CourseId = 5,
                    TeacherId = 100,
                    QRToken = $"TOKEN_{i}",
                    ExpiryTime = DateTime.UtcNow.AddMinutes(10),
                    Status = SessionStatuses.Ended
                });
            }
            _context.AttendanceSessions.AddRange(sessions);

            // Student attended only 2 out of 4 (50% attendance)
            _context.AttendanceRecords.AddRange(new[]
            {
                new AttendanceRecord { StudentId = 10, SessionId = 11, Status = AttendanceStatuses.Present },
                new AttendanceRecord { StudentId = 10, SessionId = 12, Status = AttendanceStatuses.Present }
                // Absent for sessions 13 and 14 (no records, meaning absent)
            });

            _context.SaveChanges();

            // Act
            await _attendanceService.CheckAndSendLowAttendanceWarningsAsync(5);

            // Assert
            _emailServiceMock.Verify(m => m.SendAttendanceWarningAsync(
                It.Is<string>(e => e == "student@test.com"),
                It.Is<string>(n => n == "John Doe"),
                It.Is<string>(c => c == "OOP"),
                It.Is<double>(p => p == 50.0)
            ), Times.Once);
        }

        public void Dispose()
        {
            _context.Dispose();
            _unitOfWork.Dispose();
        }
    }
}
