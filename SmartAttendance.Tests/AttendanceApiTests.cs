using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;
using SmartAttendance.Core.Entities;
using SmartAttendance.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace SmartAttendance.Tests
{
    public class AttendanceApiTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory<Program> _factory;

        public AttendanceApiTests(CustomWebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private async Task AuthenticateAsStudentAsync()
        {
            var loginRequest = new LoginRequest { Email = "student@integration.com", Password = "Student@123" };
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.Token);
        }

        [Fact]
        public async Task ScanToken_AsEnrolledStudent_ReturnsOkAndMarksPresent()
        {
            // Arrange
            await AuthenticateAsStudentAsync();

            string token = Guid.NewGuid().ToString("N");

            // Seed a session in the DB directly
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.AttendanceSessions.Add(new AttendanceSession
                {
                    SessionId = 501,
                    CourseId = 10,
                    TeacherId = 102,
                    QRToken = token,
                    SessionDate = DateTime.UtcNow.Date,
                    StartTime = DateTime.UtcNow.TimeOfDay,
                    EndTime = DateTime.UtcNow.AddMinutes(15).TimeOfDay,
                    ExpiryTime = DateTime.UtcNow.AddMinutes(15),
                    Status = SessionStatuses.Active
                });
                await db.SaveChangesAsync();
            }

            var request = new ScanAttendanceRequest { QRToken = token };

            // Act
            var response = await _client.PostAsJsonAsync("/api/attendance/scan", request);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<ScanAttendanceResponse>();
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.Equal("Present", result.Status);
        }

        [Fact]
        public async Task ScanToken_WithExpiredToken_ReturnsBadRequest()
        {
            // Arrange
            await AuthenticateAsStudentAsync();

            string token = Guid.NewGuid().ToString("N");

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.AttendanceSessions.Add(new AttendanceSession
                {
                    SessionId = 502,
                    CourseId = 10,
                    TeacherId = 102,
                    QRToken = token,
                    SessionDate = DateTime.UtcNow.Date,
                    StartTime = DateTime.UtcNow.AddMinutes(-20).TimeOfDay,
                    EndTime = DateTime.UtcNow.AddMinutes(-10).TimeOfDay,
                    ExpiryTime = DateTime.UtcNow.AddMinutes(-10),
                    Status = SessionStatuses.Active
                });
                await db.SaveChangesAsync();
            }

            var request = new ScanAttendanceRequest { QRToken = token };

            // Act
            var response = await _client.PostAsJsonAsync("/api/attendance/scan", request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<ScanAttendanceResponse>();
            Assert.NotNull(result);
            Assert.False(result.Success);
            Assert.Contains("expired", result.Message, StringComparison.OrdinalIgnoreCase);
        }
    }
}
