using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;
using Xunit;

namespace SmartAttendance.Tests
{
    public class AuthApiTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public AuthApiTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Login_WithCorrectCredentials_ReturnsOkWithToken()
        {
            // Arrange
            var loginRequest = new LoginRequest
            {
                Email = "teacher@integration.com",
                Password = "Teacher@123"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
            Assert.NotNull(result);
            Assert.NotEmpty(result.Token);
            Assert.NotEmpty(result.RefreshToken);
            Assert.Equal("teacher@integration.com", result.Email);
            Assert.Equal("Dr. Alice", result.FullName);
            Assert.Equal("Teacher", result.Role);
        }

        [Fact]
        public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
        {
            // Arrange
            var loginRequest = new LoginRequest
            {
                Email = "teacher@integration.com",
                Password = "WrongPassword!"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

            // Assert
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task RegisterStudent_WithValidDetails_ReturnsSuccess()
        {
            // Arrange
            var registerRequest = new RegisterStudentRequest
            {
                RollNumber = "SE-2023-99",
                FirstName = "David",
                LastName = "Jones",
                Email = "david@integration.com",
                Phone = "+1555111222",
                Semester = 4,
                ProgramId = 1,
                DepartmentId = 1,
                Password = "Student@123"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/register-student", registerRequest);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task RegisterStudent_WithDuplicateEmail_ReturnsBadRequest()
        {
            // Arrange
            var registerRequest = new RegisterStudentRequest
            {
                RollNumber = "SE-2023-98",
                FirstName = "David",
                LastName = "Jones",
                Email = "student@integration.com", // Duplicate
                Phone = "+1555111222",
                Semester = 4,
                ProgramId = 1,
                DepartmentId = 1,
                Password = "Student@123"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/register-student", registerRequest);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task RefreshToken_WithInvalidToken_ReturnsBadRequest()
        {
            // Arrange
            var refreshRequest = new TokenRequest
            {
                Token = "InvalidJwtTokenStr",
                RefreshToken = "InvalidRefreshTokenStr"
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
