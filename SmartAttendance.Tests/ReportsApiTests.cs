using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using SmartAttendance.Core.DTOs;
using Xunit;

namespace SmartAttendance.Tests
{
    public class ReportsApiTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public ReportsApiTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        private async Task AuthenticateAsUserAsync(string email, string password)
        {
            var loginRequest = new LoginRequest { Email = email, Password = password };
            var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
            var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.Token);
        }

        [Fact]
        public async Task GetStudentPdf_AsAuthorizedStudent_ReturnsPdfFile()
        {
            // Arrange
            await AuthenticateAsUserAsync("student@integration.com", "Student@123");

            // Act
            var response = await _client.GetAsync("/api/reports/student/103/pdf");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

            var bytes = await response.Content.ReadAsByteArrayAsync();
            Assert.NotNull(bytes);
            Assert.NotEmpty(bytes);
        }

        [Fact]
        public async Task GetCoursePdf_AsTeacher_ReturnsPdfFile()
        {
            // Arrange
            await AuthenticateAsUserAsync("teacher@integration.com", "Teacher@123");

            // Act
            var response = await _client.GetAsync("/api/reports/course/10/pdf");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

            var bytes = await response.Content.ReadAsByteArrayAsync();
            Assert.NotNull(bytes);
            Assert.NotEmpty(bytes);
        }

        [Fact]
        public async Task GetCourseExcel_AsTeacher_ReturnsExcelFile()
        {
            // Arrange
            await AuthenticateAsUserAsync("teacher@integration.com", "Teacher@123");

            // Act
            var response = await _client.GetAsync("/api/reports/course/10/excel");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);

            var bytes = await response.Content.ReadAsByteArrayAsync();
            Assert.NotNull(bytes);
            Assert.NotEmpty(bytes);
        }
    }
}
