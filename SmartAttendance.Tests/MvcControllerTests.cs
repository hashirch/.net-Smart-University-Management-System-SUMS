using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Xunit;

namespace SmartAttendance.Tests
{
    public class MvcControllerTests : IClassFixture<CustomWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public MvcControllerTests(CustomWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
            {
                AllowAutoRedirect = false
            });
        }

        private async Task<(string token, IEnumerable<string> cookies)> GetAntiForgeryValuesAsync(int port = 5002)
        {
            var response = await _client.GetAsync($"http://localhost:{port}/Account/Login");
            var content = await response.Content.ReadAsStringAsync();

            var match = Regex.Match(content, @"name=""__RequestVerificationToken"".*?value=""([^""]+)""");
            if (!match.Success)
            {
                match = Regex.Match(content, @"value=""([^""]+)"".*?name=""__RequestVerificationToken""");
            }

            var token = match.Success ? match.Groups[1].Value : string.Empty;

            response.Headers.TryGetValues("Set-Cookie", out var cookies);
            return (token, cookies ?? Array.Empty<string>());
        }

        [Fact]
        public async Task Login_Get_ReturnsLoginView()
        {
            // Act
            var response = await _client.GetAsync("http://localhost:5002/Account/Login");

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Sign In", content);
            Assert.Contains("Email Address", content);
        }

        [Fact]
        public async Task AccountLogin_WithValidCredentials_SetsCookieAndRedirects()
        {
            // Arrange
            var (token, cookies) = await GetAntiForgeryValuesAsync(5002);

            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5002/Account/Login");
            foreach (var cookie in cookies)
            {
                request.Headers.Add("Cookie", cookie);
            }

            var formFields = new Dictionary<string, string>
            {
                { "__RequestVerificationToken", token },
                { "Email", "teacher@integration.com" },
                { "Password", "Teacher@123" }
            };
            request.Content = new FormUrlEncodedContent(formFields);

            // Act
            var response = await _client.SendAsync(request);

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var redirectUrl = response.Headers.Location?.ToString();
            Assert.Contains("/Teacher/Dashboard", redirectUrl ?? "");
        }

        [Fact]
        public async Task AccountLogin_WithInvalidCredentials_ReturnsOkWithLoginViewAndErrors()
        {
            // Arrange
            var (token, cookies) = await GetAntiForgeryValuesAsync(5002);

            var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5002/Account/Login");
            foreach (var cookie in cookies)
            {
                request.Headers.Add("Cookie", cookie);
            }

            var formFields = new Dictionary<string, string>
            {
                { "__RequestVerificationToken", token },
                { "Email", "teacher@integration.com" },
                { "Password", "WrongPassword!" }
            };
            request.Content = new FormUrlEncodedContent(formFields);

            // Act
            var response = await _client.SendAsync(request);

            // Assert
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var content = await response.Content.ReadAsStringAsync();
            Assert.Contains("Invalid email or password", content);
        }

        [Fact]
        public async Task AdminDashboard_WhenUnauthorized_RedirectsToLogin()
        {
            // Act
            var response = await _client.GetAsync("http://localhost:5001/Admin/Dashboard");

            // Assert
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var redirectUrl = response.Headers.Location?.ToString();
            Assert.Contains("/Account/Login", redirectUrl ?? "");
        }

        [Fact]
        public async Task Teacher_StartSession_GeneratesActiveSessionWithQrCode()
        {
            // 1. Log in
            var (token, loginCookies) = await GetAntiForgeryValuesAsync(5002);

            var loginRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5002/Account/Login");
            foreach (var cookie in loginCookies)
            {
                loginRequest.Headers.Add("Cookie", cookie);
            }

            var formFields = new Dictionary<string, string>
            {
                { "__RequestVerificationToken", token },
                { "Email", "teacher@integration.com" },
                { "Password", "Teacher@123" }
            };
            loginRequest.Content = new FormUrlEncodedContent(formFields);

            var loginResponse = await _client.SendAsync(loginRequest);
            Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

            // Get session cookies
            loginResponse.Headers.TryGetValues("Set-Cookie", out var sessionCookies);
            Assert.NotNull(sessionCookies);

            // 2. GET StartSession to get anti-forgery token
            var startSessionGetRequest = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5002/Teacher/StartSession?courseId=10");
            foreach (var cookie in sessionCookies)
            {
                startSessionGetRequest.Headers.Add("Cookie", cookie);
            }

            var startSessionGetResponse = await _client.SendAsync(startSessionGetRequest);
            Assert.Equal(HttpStatusCode.OK, startSessionGetResponse.StatusCode);

            var getHtmlContent = await startSessionGetResponse.Content.ReadAsStringAsync();
            var tokenMatch = Regex.Match(getHtmlContent, @"name=""__RequestVerificationToken"".*?value=""([^""]+)""");
            if (!tokenMatch.Success)
            {
                tokenMatch = Regex.Match(getHtmlContent, @"value=""([^""]+)"".*?name=""__RequestVerificationToken""");
            }
            var startSessionToken = tokenMatch.Success ? tokenMatch.Groups[1].Value : string.Empty;

            // 3. POST StartSession
            var startSessionPostRequest = new HttpRequestMessage(HttpMethod.Post, "http://localhost:5002/Teacher/StartSession");
            foreach (var cookie in sessionCookies)
            {
                startSessionPostRequest.Headers.Add("Cookie", cookie);
            }

            var startSessionPostFields = new Dictionary<string, string>
            {
                { "__RequestVerificationToken", startSessionToken },
                { "CourseId", "10" },
                { "DurationMinutes", "5" }
            };
            startSessionPostRequest.Content = new FormUrlEncodedContent(startSessionPostFields);

            var startSessionPostResponse = await _client.SendAsync(startSessionPostRequest);
            Assert.Equal(HttpStatusCode.Redirect, startSessionPostResponse.StatusCode);
            var activeSessionUrl = startSessionPostResponse.Headers.Location?.ToString();
            Assert.Contains("/Teacher/ActiveSession", activeSessionUrl ?? "");

            // 4. GET ActiveSession
            var activeSessionRequest = new HttpRequestMessage(HttpMethod.Get, $"http://localhost:5002{activeSessionUrl}");
            foreach (var cookie in sessionCookies)
            {
                activeSessionRequest.Headers.Add("Cookie", cookie);
            }

            var activeSessionResponse = await _client.SendAsync(activeSessionRequest);
            Assert.Equal(HttpStatusCode.OK, activeSessionResponse.StatusCode);

            var activeSessionContent = await activeSessionResponse.Content.ReadAsStringAsync();
            // Assert that the image source is indeed rendering base64 QR code and is not empty
            Assert.Contains("data:image/png;base64,", activeSessionContent);
            Assert.Contains("alt=\"Session QR Code\"", activeSessionContent);

            // Extract base64 image data and assert it is a valid base64 string
            var imageMatch = Regex.Match(activeSessionContent, @"src=""data:image/png;base64,([^""]+)""");
            Assert.True(imageMatch.Success, "QR Code image tag with base64 data should be found");
            var base64Data = imageMatch.Groups[1].Value;
            Assert.NotEmpty(base64Data);
            
            // Check that it's decodeable
            var imageBytes = Convert.FromBase64String(base64Data);
            Assert.NotEmpty(imageBytes);
        }
    }
}
