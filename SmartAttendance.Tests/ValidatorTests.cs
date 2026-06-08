using FluentValidation.TestHelper;
using SmartAttendance.Application.Validators;
using SmartAttendance.Core.DTOs;
using Xunit;

namespace SmartAttendance.Tests
{
    public class ValidatorTests
    {
        private readonly LoginRequestValidator _loginValidator;
        private readonly RegisterStudentRequestValidator _studentValidator;
        private readonly RegisterTeacherRequestValidator _teacherValidator;
        private readonly StartSessionRequestValidator _startSessionValidator;
        private readonly ManualAttendanceRequestValidator _manualValidator;

        public ValidatorTests()
        {
            _loginValidator = new LoginRequestValidator();
            _studentValidator = new RegisterStudentRequestValidator();
            _teacherValidator = new RegisterTeacherRequestValidator();
            _startSessionValidator = new StartSessionRequestValidator();
            _manualValidator = new ManualAttendanceRequestValidator();
        }

        [Fact]
        public void LoginRequest_WithEmptyFields_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new LoginRequest { Email = "", Password = "" };
            var result = _loginValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email);
            result.ShouldHaveValidationErrorFor(x => x.Password);
        }

        [Fact]
        public void LoginRequest_WithInvalidEmail_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new LoginRequest { Email = "invalid-email-format", Password = "Password123" };
            var result = _loginValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Email);
        }

        [Fact]
        public void RegisterStudentRequest_WithInvalidRollNumber_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new RegisterStudentRequest { RollNumber = "Invalid Roll %#" };
            var result = _studentValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.RollNumber);
        }

        [Fact]
        public void RegisterStudentRequest_WithOutOfRangeSemester_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new RegisterStudentRequest { Semester = 15 }; // Limit is 12
            var result = _studentValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Semester);
        }

        [Fact]
        public void RegisterTeacherRequest_WithInvalidPhone_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new RegisterTeacherRequest { Phone = "123" }; // Short invalid format
            var result = _teacherValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Phone);
        }

        [Fact]
        public void StartSessionRequest_WithInvalidDuration_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new StartSessionRequest { CourseId = 1, TeacherId = 1, DurationMinutes = 500 }; // Max is 120
            var result = _startSessionValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.DurationMinutes);
        }

        [Fact]
        public void ManualAttendanceRequest_WithInvalidStatus_ShouldHaveValidationError()
        {
            // Arrange & Act
            var request = new ManualAttendanceRequest { SessionId = 1, StudentId = 1, Status = "SuperPresent" }; // Invalid status
            var result = _manualValidator.TestValidate(request);

            // Assert
            result.ShouldHaveValidationErrorFor(x => x.Status);
        }

        [Fact]
        public void QrCodeService_GenerateQrCode_ShouldReturnNonEmptyBase64String()
        {
            // Arrange
            var qrService = new SmartAttendance.Infrastructure.Services.QrCodeService();

            // Act
            var result = qrService.GenerateQrCodeBase64("https://localhost:5297/attendance/scan/TEST");

            // Save to file to verify it visually
            byte[] bytes = Convert.FromBase64String(result);
            System.IO.File.WriteAllBytes("/home/hashir/.gemini/antigravity-ide/brain/184334eb-6baf-457c-8ee4-0482907f8af9/qr.png", bytes);

            // Assert
            Assert.NotNull(result);
            Assert.NotEmpty(result);
        }
    }
}
