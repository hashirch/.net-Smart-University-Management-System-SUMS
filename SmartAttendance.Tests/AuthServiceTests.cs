using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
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
    public class AuthServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly Mock<IConfiguration> _configMock;
        private readonly IAuthService _authService;

        public AuthServiceTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _unitOfWork = new UnitOfWork(_context);
            _configMock = new Mock<IConfiguration>();

            // Mock JWT configuration
            _configMock.Setup(c => c["Jwt:Secret"]).Returns("SuperSecretKeyEnsureToChangeThisInProduction123!");
            _configMock.Setup(c => c["Jwt:ExpiryMinutes"]).Returns("60");
            _configMock.Setup(c => c["Jwt:Issuer"]).Returns("SmartAttendance");
            _configMock.Setup(c => c["Jwt:Audience"]).Returns("SmartAttendanceWeb");

            _authService = new AuthService(_unitOfWork, _configMock.Object);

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
            _context.Departments.Add(new Department { DepartmentId = 1, DepartmentCode = "CS", DepartmentName = "Computer Science" });
            _context.Programs.Add(new ProgramEntity { ProgramId = 1, ProgramName = "BSCS", Duration = 4, DepartmentId = 1 });

            // Seed a default active teacher user (password hashed: Teacher@123)
            var teacherUser = new User
            {
                Id = 20,
                Email = "teacher@test.com",
                FullName = "Dr. Alice Smith",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Teacher@123"),
                Phone = "+123",
                RoleId = 2,
                IsActive = true
            };
            _context.Users.Add(teacherUser);
            _context.Teachers.Add(new Teacher { TeacherId = 20, DepartmentId = 1 });

            // Seed an inactive user
            var inactiveUser = new User
            {
                Id = 30,
                Email = "inactive@test.com",
                FullName = "Inactive User",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User@123"),
                RoleId = 3,
                IsActive = false
            };
            _context.Users.Add(inactiveUser);

            _context.SaveChanges();
        }

        [Fact]
        public async Task Login_WithCorrectCredentials_ShouldReturnLoginResponse()
        {
            // Arrange
            var request = new LoginRequest { Email = "teacher@test.com", Password = "Teacher@123" };

            // Act
            var response = await _authService.LoginAsync(request);

            // Assert
            Assert.NotNull(response);
            Assert.Equal("teacher@test.com", response.Email);
            Assert.Equal("Dr. Alice Smith", response.FullName);
            Assert.Equal(UserRoles.Teacher, response.Role);
            Assert.NotEmpty(response.Token);
            Assert.NotEmpty(response.RefreshToken);
            
            // Verify refresh token was stored in DB
            var dbUser = await _context.Users.FindAsync(20);
            Assert.NotNull(dbUser);
            Assert.Equal(response.RefreshToken, dbUser.RefreshToken);
            Assert.NotNull(dbUser.RefreshTokenExpiry);
        }

        [Fact]
        public async Task Login_WithIncorrectPassword_ShouldReturnNull()
        {
            // Arrange
            var request = new LoginRequest { Email = "teacher@test.com", Password = "WrongPassword!" };

            // Act
            var response = await _authService.LoginAsync(request);

            // Assert
            Assert.Null(response);
        }

        [Fact]
        public async Task Login_WithInactiveUser_ShouldReturnNull()
        {
            // Arrange
            var request = new LoginRequest { Email = "inactive@test.com", Password = "User@123" };

            // Act
            var response = await _authService.LoginAsync(request);

            // Assert
            Assert.Null(response);
        }

        [Fact]
        public async Task RegisterStudent_WithValidDetails_ShouldRegisterSuccessfully()
        {
            // Arrange
            var request = new RegisterStudentRequest
            {
                RollNumber = "CS-2023-99",
                FirstName = "Bobby",
                LastName = "Tables",
                Email = "bobby@student.com",
                Phone = "+1555000999",
                Semester = 4,
                ProgramId = 1,
                DepartmentId = 1,
                Password = "Student@123"
            };

            // Act
            var success = await _authService.RegisterStudentAsync(request);

            // Assert
            Assert.True(success);
            
            var user = _context.Users.FirstOrDefault(u => u.Email == "bobby@student.com");
            Assert.NotNull(user);
            Assert.Equal("Bobby Tables", user.FullName);
            Assert.Equal(3, user.RoleId); // Student Role
            
            var student = _context.Students.FirstOrDefault(s => s.StudentId == user.Id);
            Assert.NotNull(student);
            Assert.Equal("CS-2023-99", student.RollNumber);
        }

        [Fact]
        public async Task RegisterStudent_WithDuplicateEmail_ShouldReturnFalse()
        {
            // Arrange
            var request = new RegisterStudentRequest
            {
                RollNumber = "CS-2023-99",
                FirstName = "Bobby",
                LastName = "Tables",
                Email = "teacher@test.com", // Already exists
                Phone = "+123",
                Semester = 4,
                ProgramId = 1,
                DepartmentId = 1,
                Password = "Student@123"
            };

            // Act
            var success = await _authService.RegisterStudentAsync(request);

            // Assert
            Assert.False(success);
        }

        [Fact]
        public async Task RegisterTeacher_WithValidDetails_ShouldRegisterSuccessfully()
        {
            // Arrange
            var request = new RegisterTeacherRequest
            {
                Name = "Dr. Bob Miller",
                Email = "bob@faculty.com",
                Phone = "+1999888777",
                DepartmentId = 1,
                Password = "Teacher@123"
            };

            // Act
            var success = await _authService.RegisterTeacherAsync(request);

            // Assert
            Assert.True(success);

            var user = _context.Users.FirstOrDefault(u => u.Email == "bob@faculty.com");
            Assert.NotNull(user);
            Assert.Equal(2, user.RoleId); // Teacher Role

            var teacher = _context.Teachers.FirstOrDefault(t => t.TeacherId == user.Id);
            Assert.NotNull(teacher);
            Assert.Equal(1, teacher.DepartmentId);
        }

        [Fact]
        public async Task ChangePassword_WithValidCurrentPassword_ShouldUpdatePassword()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                Email = "teacher@test.com",
                CurrentPassword = "Teacher@123",
                NewPassword = "NewTeacher@123"
            };

            // Act
            var success = await _authService.ChangePasswordAsync(request);

            // Assert
            Assert.True(success);
            
            var dbUser = await _context.Users.FindAsync(20);
            Assert.NotNull(dbUser);
            Assert.True(BCrypt.Net.BCrypt.Verify("NewTeacher@123", dbUser.PasswordHash));
        }

        [Fact]
        public async Task ChangePassword_WithInvalidCurrentPassword_ShouldReturnFalse()
        {
            // Arrange
            var request = new ChangePasswordRequest
            {
                Email = "teacher@test.com",
                CurrentPassword = "WrongPassword!",
                NewPassword = "NewTeacher@123"
            };

            // Act
            var success = await _authService.ChangePasswordAsync(request);

            // Assert
            Assert.False(success);
        }

        [Fact]
        public async Task ResetPassword_WithCorrectToken_ShouldResetPassword()
        {
            // Arrange
            var request = new ResetPasswordRequest
            {
                Email = "teacher@test.com",
                Token = "RESET123",
                NewPassword = "ResetPassword@123"
            };

            // Act
            var success = await _authService.ResetPasswordAsync(request);

            // Assert
            Assert.True(success);

            var dbUser = await _context.Users.FindAsync(20);
            Assert.NotNull(dbUser);
            Assert.True(BCrypt.Net.BCrypt.Verify("ResetPassword@123", dbUser.PasswordHash));
        }

        [Fact]
        public async Task ResetPassword_WithInvalidToken_ShouldReturnFalse()
        {
            // Arrange
            var request = new ResetPasswordRequest
            {
                Email = "teacher@test.com",
                Token = "WRONG_TOKEN",
                NewPassword = "ResetPassword@123"
            };

            // Act
            var success = await _authService.ResetPasswordAsync(request);

            // Assert
            Assert.False(success);
        }

        public void Dispose()
        {
            _context.Dispose();
            _unitOfWork.Dispose();
        }
    }
}
