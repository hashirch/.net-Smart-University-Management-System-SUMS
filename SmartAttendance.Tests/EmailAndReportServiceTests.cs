using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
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
    public class EmailAndReportServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly IReportService _reportService;

        public EmailAndReportServiceTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _unitOfWork = new UnitOfWork(_context);
            _emailService = new EmailService(_unitOfWork);
            _reportService = new ReportService(_unitOfWork);

            SeedDatabase();
        }

        private void SeedDatabase()
        {
            // Seed default SMTP
            var smtp = new SmtpSettings
            {
                Server = "localhost",
                Port = 25,
                SenderName = "Test System",
                SenderEmail = "test@system.com",
                Username = "",
                Password = "",
                EnableSsl = false
            };
            _context.SmtpSettings.Add(smtp);

            // Seed Department and Student
            _context.Departments.Add(new Department { DepartmentId = 1, DepartmentCode = "CS", DepartmentName = "CS" });
            _context.Programs.Add(new ProgramEntity { ProgramId = 1, ProgramName = "BSCS", Duration = 4, DepartmentId = 1 });
            _context.Users.Add(new User { Id = 50, Email = "student@test.com", FullName = "Bobby Carter", RoleId = 3 });
            _context.Students.Add(new Student { StudentId = 50, RollNumber = "CS-001", ProgramId = 1, DepartmentId = 1 });
            
            // Seed Course
            _context.Courses.Add(new Course { CourseId = 2, CourseCode = "CS-101", CourseName = "Programming", Semester = 4 });
            _context.Enrollments.Add(new Enrollment { StudentId = 50, CourseId = 2 });

            _context.SaveChanges();
        }

        [Fact]
        public async Task SendEmail_WithUnreachableServer_ShouldLogErrorAsFailed()
        {
            // Arrange
            // Host is set to localhost, port 25, which should be unreachable in test sandbox environment

            // Act
            var success = await _emailService.SendEmailAsync("student@test.com", "Test Subject", "Test Body");

            // Assert
            Assert.False(success); // SMTP connection should fail in sandbox
            
            // Ensure email audit log was written
            var logs = _context.EmailLogs.ToList();
            Assert.Single(logs);
            Assert.Equal("Failed", logs[0].Status);
            Assert.Equal("student@test.com", logs[0].RecipientEmail);
            Assert.NotNull(logs[0].ErrorMessage);
        }

        [Fact]
        public async Task SaveSmtpSettings_ShouldUpdateSettingsCorrectly()
        {
            // Arrange
            var newSettings = new SmtpSettings
            {
                Server = "smtp.myuni.com",
                Port = 465,
                SenderName = "Uni Admin",
                SenderEmail = "admin@myuni.com",
                Username = "username",
                Password = "pwd",
                EnableSsl = true
            };

            // Act
            await _emailService.SaveSmtpSettingsAsync(newSettings);

            // Assert
            var settings = await _emailService.GetSmtpSettingsAsync();
            Assert.NotNull(settings);
            Assert.Equal("smtp.myuni.com", settings.Server);
            Assert.Equal(465, settings.Port);
            Assert.True(settings.EnableSsl);
            Assert.Equal("Uni Admin", settings.SenderName);
        }

        [Fact]
        public async Task GenerateStudentAttendancePdf_ShouldReturnValidBytes()
        {
            // Arrange
            var filter = new ReportFilterDto();

            // Act
            var pdfBytes = await _reportService.GenerateStudentAttendancePdfAsync(50, filter);

            // Assert
            Assert.NotNull(pdfBytes);
            Assert.NotEmpty(pdfBytes);
            Assert.True(pdfBytes.Length > 100); // PDF file header should exist
        }

        [Fact]
        public async Task GenerateCourseAttendancePdf_ShouldReturnValidBytes()
        {
            // Arrange
            var filter = new ReportFilterDto();

            // Act
            var pdfBytes = await _reportService.GenerateCourseAttendancePdfAsync(2, filter);

            // Assert
            Assert.NotNull(pdfBytes);
            Assert.NotEmpty(pdfBytes);
            Assert.True(pdfBytes.Length > 100);
        }

        [Fact]
        public async Task GenerateCourseAttendanceExcel_ShouldReturnValidBytes()
        {
            // Arrange
            var filter = new ReportFilterDto();

            // Act
            var excelBytes = await _reportService.GenerateCourseAttendanceExcelAsync(2, filter);

            // Assert
            Assert.NotNull(excelBytes);
            Assert.NotEmpty(excelBytes);
            Assert.True(excelBytes.Length > 100);
        }

        [Fact]
        public async Task GenerateUniversityAttendancePdf_ShouldReturnValidBytes()
        {
            // Arrange
            var filter = new ReportFilterDto();

            // Act
            var pdfBytes = await _reportService.GenerateUniversityAttendancePdfAsync(filter);

            // Assert
            Assert.NotNull(pdfBytes);
            Assert.NotEmpty(pdfBytes);
            Assert.True(pdfBytes.Length > 100);
        }

        public void Dispose()
        {
            _context.Dispose();
            _unitOfWork.Dispose();
        }
    }
}
